---
type: migration
title: FrontComposer BMad Method v6 to v7 migration plan
status: done
created: 2026-12-04
previous_run_status: done
follow_up: 2027-01-02
---

# FrontComposer BMad Method v6 to v7 migration plan

Approval applies to the scope below. No source was moved, staged, committed, or pushed.

## Decisions and proposed defaults

| Question | Answer and reason |
| --- | --- |
| Source folders | Use the configured `_bmad-output/planning-artifacts` (296 files) and `_bmad-output/implementation-artifacts` (563 files), plus the linked standalone GOV-1 spec (3 files). No additional folders were named. |
| Store ownership | Keep `_bmad-output` in FrontComposer to preserve Git history. No other repository and no workspace move. |
| Document grouping | One `initiative-frontcomposer`. The flat PRD, architecture and UX are the canonical sources. Dated runs and GOV-1 belong to the same initiative and remain separate editions, not competing plans. Preserve the existing historical archives. |
| Finish work in v6 first? | **No. Carry active work into v7**, per the user's reply. Preserve current lifecycle and unresolved gates. |
| Story 16.3 | Carry as `in-progress`, matching both sources. Map its recorded baseline `695d23149c56a6104e81d23a54116b4fb914df95` to `baseline_revision`. This grants no runtime, G-3, or release approval. |
| Story 17.2 | Carry as `in-review` pending reconciliation, as proposed. The build record says `done` and holds exact-runbook approval. The sprint tracker has not closed review, and that approval does not discharge Story 17.8 or the independent GOV-I/G-8 gates. Preserve both facts. |
| Unstarted records | Fold them into the entries while keeping originals unchanged in `archive-v6`. Do not equate an early record with completed work. |
| Standalone records | Keep loose specs and legacy release/governance records as direct inputs/history unless explicitly placed. Do not mint tickets or assign statuses from filenames alone. |
| Deferred-work ledger | **Original proposal, superseded by the approved ledger amendment below.** Keep the 1,681,793-byte live ledger and two archives in place. The file-size hook/CI allowlist and a diagnostic test expect the exact current path. A path-only move is not safe. |

Detection matched `epics.md`, `sprint-status.yaml`, numbered route/status records, dated architecture/UX main files, and `spec-gov-1/SPEC.md`. No v7 preview tree or pre-release `spec-<slug>.md` + `.memlog.md` fold was found. GOV-1 has no `stories.yaml`. Move it as a document run with its owner decisions and memlog. It does not create an eighteenth epic.

Source snapshot `26e62843352389622b9633a6a79d7fbfcb9ccbfd`. Backup `.v6-v7-migration-backup-20261204-1948/` contains `_bmad/` and all 915 original output files. Both trees matched with `diff -qr`. The backup has its own `.gitignore`, is not staged, and must remain unmodified. Recheck it and the source before applying, excluding this draft.

## Cutover dependencies

**Do not apply the live moves until the existing checks and queue can read the v7 tree.** On the current checkout, `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py --project-root .` passed. In a disposable rehearsal, the validator exited 1 after the basic moves and reported missing `implementation-artifacts/sprint-status.yaml`, `planning-artifacts/` and `planning-artifacts/epics.md`. Its root detection also has a branch that skips validation when it finds no legacy anchors. That skip must not masquerade as a v7 pass.

- In separately scoped compatibility work, make the validator use the v7 ticket tree for current state, and explicitly read immutable v6 material for historical commit-scope and provenance checks. Preserve its failure semantics and prove missing or malformed v7 inputs still fail. Do not maintain two writable sources of truth.
- The active local BMad Loop configuration selects `sprint-status`. Its alternate `stories` mode reads `stories.yaml`, not the v7 `tickets.toml` layout. Verify and migrate the queue consumer before relying on Loop against the v7 store. Do not dispatch using the archived tracker.
- Keep the ledger at its old path for this migration. Triage the external consumers and path assertions in Appendix C during compatibility work. Preserve literal historical paths pinned to commits. Treat frozen approval receipts, original Git blobs and recorded hashes as immutable provenance.
- This migration does not edit outside-store code, docs, hooks, tests, CI workflows, dependencies or submodules. Compatibility work needs its own scope. Rehearse the combined transition in a disposable workspace before touching the live paths. No push.

## Move and conversion

1. Recheck the approved source hashes, target-name collisions and backup. Use `git mv` for tracked files. Use the existing clean position as checkpoint when applicable and commit the named, nonempty migration stages locally only after scope approval. Validate each exact full Conventional Commit message with the lockfile-pinned commitlint CLI before using it. Keep the backup and personal config out of Git.
2. Rename the planning folder to `initiative-frontcomposer/` and lift the document runs as mapped in Appendix B. Keep dated and numbered names. Rename main documents to their run name and add missing `type`, `title`, and `created` metadata using source provenance. A review-only run gets a same-name router, not an invented PRD. Existing historical archive contents stay byte-for-byte. Create `archive/` and `backlog/` with a `.gitkeep` when empty.
3. Build the initiative envelope and `tickets/tickets.toml` with 17 epics in source order. Derive epic goals, constraints and proposed Done when from the canonical PRD and epic prose. Keep the 31 canonical functional requirements (including FR-19a). Trace parent, epic and story requirements with v7 R IDs and retain the differing historical and current coverage maps as provenance. Do not infer completion or ownership from a reused historical ID.
4. Create epic envelopes and nested `tickets/tickets.toml` files. Use source intent, verification, criteria and explicitly evidenced prerequisites. Preserve the 11 individual child records under old 11.17–11.19 as lettered v7 IDs with their original `v6_key`. The shell-catalog alignment record joins 11.17d by its own intent. Do not mint synthetic umbrella entries or epic story leaf files. Preserve explicit sequence, including 11.20 before 11.21 before 11.22 before 11.23, and 17.17 before 17.16. Cross-repository gates remain external.
5. Produce one joined plan per story past backlog, using its source-supported build type. Rank multiple records by revision suffix, then file commit recency. Merge prior criteria and history under Prior builds and keep prior originals in `archive-v6/build-records/`. Retain approvals, evidence, frozen intent and anchor meaning. Set `baseline_revision` only from trustworthy evidence for the selected build, never from current HEAD. For a tracked non-backlog entry with no numbered build record, create a minimal plan and link any known companion.
6. Move 15 retrospectives beside their epics with `epic` metadata and only evidenced verdicts. Archive `epics.md`, `sprint-status.yaml` and numbered epic context caches unchanged. Carry 25 open/in-progress action items with owners and epic identifiers into initiative Notes. Preserve the complete `approved_change_backlog` in the archive and surface unresolved gates without duplicating tickets or granting closure.
7. Recompute moved live paths and fragments relative to the file, the project root, or config as appropriate. Do not edit archive text, left-in-place sources, historical URLs pinned at a commit, stored approvals, or signed digests. Where a live reference is approval-bound, retain the original commit/blob as provenance and add a separate live link if needed. Record already-dead links apart from newly broken links.
8. Set `[core] active_initiative = "initiative-frontcomposer"` in `_bmad/custom/config.user.toml`, preserving all other settings. No team store override, TEA path change, or installer-owned change is planned. No retired PO customization file was found. Leave the v6 source fields under setup's ownership.

### New document routers

- `initiative-frontcomposer/prd-frontcomposer-2026-09-08/prd-frontcomposer-2026-09-08.md`
- `initiative-frontcomposer/prd-frontcomposer-2026-11-20/prd-frontcomposer-2026-11-20.md`
- `initiative-frontcomposer/prd-frontcomposer-2026-11-29/prd-frontcomposer-2026-11-29.md`
- `initiative-frontcomposer/ux-frontcomposer-2026-07-05/ux-frontcomposer-2026-07-05.md`
- `initiative-frontcomposer/ux-frontcomposer-2026-09-09/ux-frontcomposer-2026-09-09.md`

## Verification record

This table records the planned proof. The completed results and inherited exceptions follow the appendices.

| Check | Expected proof |
| --- | --- |
| Source accounting | All 915 sources in the new initiative, archive/backlog, or expressly left where they are. Compare this plan with the unchanged backup. |
| Document layout | Each run keeps its contents and has a main file or router. Initiative, archive and backlog exist. |
| Older versions | Dated/numbered editions are preserved, including those already archived. |
| Ticket totals | `uv run _bmad/method/scripts/tickets.py --project-root . status _bmad-output/initiative-frontcomposer` reports 17 epics and 142 entries, distinct from backlog. |
| Ticket identity | Use `tickets.py find` for each expected entry and plan, including all 11 lettered child IDs. Check no epic story leaf files. |
| Lifecycle and evidence | 124 done, 16 backlog, one in progress and one in review. Check build types, recorded baselines, missing baseline disclosure and retrospective metadata. |
| Requirements | Resolve every epic and entry `covers` ID and verify every canonical coverage-map requirement has an entry. Report a source conflict and seek correction instead of inventing coverage. |
| Embedded spec folds | None expected. Verify no pre-release shape remains. GOV-1 remains a regular document run. |
| Live references | Verify paths and anchors resolve to their original targets, except documented pre-existing dead links. Byte-compare archives and files left in place. |
| Active initiative | Resolve merged config and run `tickets.py status` with no directory argument. |
| Module paths | Confirm no moved configured module folder was missed and TEA paths are unchanged. |
| Git ownership/history | Same Git root, one store, no submodule changes. Trace renamed tracked files with `git log --follow`. |
| Backup | Compare both trees and confirm Git ignores the backup. |
| Decisions and record | Record approved scope, file disposition, baseline gaps, unresolved external references and every check result before marking done. |
| Repository continuity | Test the v7-aware story validator and failure cases, actual Loop queue source, affected path-dependent tests, file-size guard and `git diff --check`. No disabled gates. |

## Appendix A — Proposed epic and story crosswalk

The 142 source rows remain separate, including the 11 lettered children of Epic 11.
The original tracker keys are listed verbatim. Each named plan sits under its epic's `tickets/`.

### Epic 1 — Shell Foundation & Bootstrap

`initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 0 | `1-0-shell-integration-spike-verify-the-bootstrap-table-apis` | done | `story-shell-integration-spike-verify-the-bootstrap-table-apis-plan.md` ← 1-0-shell-integration-spike-verify-the-bootstrap-table-apis.md |
| 1 | `1-1-bootstrap-a-minimal-bootable-shell` | done | `story-bootstrap-a-minimal-bootable-shell-plan.md` ← 1-1-bootstrap-a-minimal-bootable-shell.md |
| 2 | `1-2-confirm-and-apply-the-fc-lyt-page-layout-contract` | done | `story-confirm-and-apply-the-fc-lyt-page-layout-contract-plan.md` ← 1-2-confirm-and-apply-the-fc-lyt-page-layout-contract.md |
| 3 | `1-3-establish-fc-a11y-accessibility-primitives-as-a-ready-gate` | done | `story-establish-fc-a11y-accessibility-primitives-as-a-ready-gate-plan.md` ← 1-3-establish-fc-a11y-accessibility-primitives-as-a-ready-gate.md |
| 4 | `1-4-establish-fc-l10n-shell-string-ownership` | done | `story-establish-fc-l10n-shell-string-ownership-plan.md` ← 1-4-establish-fc-l10n-shell-string-ownership.md |
| 5 | `1-5-produce-the-fc-doc-component-documentation-contract` | done | `story-produce-the-fc-doc-component-documentation-contract-plan.md` ← 1-5-produce-the-fc-doc-component-documentation-contract.md |
| 6 | `1-6-theme-density-and-settings-persistence` | done | `story-theme-density-and-settings-persistence-plan.md` ← 1-6-theme-density-and-settings-persistence.md |

### Epic 2 — Read-Only Projection Experience *(the read-only MVP)*

`initiative-frontcomposer/tickets/epic-read-only-projection-experience` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `2-1-render-a-projection-from-a-projection-type` | done | `story-render-a-projection-from-a-projection-type-plan.md` ← 2-1-render-a-projection-from-a-projection-type.md |
| 2 | `2-2-registry-driven-navigation-and-home-directory` | done | `story-registry-driven-navigation-and-home-directory-plan.md` ← 2-2-registry-driven-navigation-and-home-directory.md |
| 3 | `2-3-datagrid-filtering-status-and-empty-loading-states` | done | `story-datagrid-filtering-status-and-empty-loading-states-plan.md` ← 2-3-datagrid-filtering-status-and-empty-loading-states.md |
| 4 | `2-4-accessible-expand-in-row-detail` | done | `story-accessible-expand-in-row-detail-plan.md` ← 2-4-accessible-expand-in-row-detail.md |
| 5 | `2-5-column-prioritization-for-wide-projections` | done | `story-column-prioritization-for-wide-projections-plan.md` ← 2-5-column-prioritization-for-wide-projections.md |
| 6 | `2-6-live-projection-updates-with-reconnect-reconciliation` | done | `story-live-projection-updates-with-reconnect-reconciliation-plan.md` ← 2-6-live-projection-updates-with-reconnect-reconciliation.md |
| 7 | `2-7-command-palette-discovery-and-global-search` | done | `story-command-palette-discovery-and-global-search-plan.md` ← 2-7-command-palette-discovery-and-global-search.md |
| 8 | `2-8-confirm-the-fc-tbl-table-api-contract` | done | `story-confirm-the-fc-tbl-table-api-contract-plan.md` ← 2-8-confirm-the-fc-tbl-table-api-contract.md |

### Epic 3 — Command Authoring & Lifecycle

`initiative-frontcomposer/tickets/epic-command-authoring-lifecycle` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `3-1-generate-a-command-form-from-a-command-type` | done | `story-generate-a-command-form-from-a-command-type-plan.md` ← 3-1-generate-a-command-form-from-a-command-type.md |
| 2 | `3-2-apply-the-density-rule-to-command-forms` | done | `story-apply-the-density-rule-to-command-forms-plan.md` ← 3-2-apply-the-density-rule-to-command-forms.md |
| 3 | `3-3-confirm-the-fc-cmd-pending-identity-and-correlation-contract` | done | `story-confirm-the-fc-cmd-pending-identity-and-correlation-contract-plan.md` ← 3-3-confirm-the-fc-cmd-pending-identity-and-correlation-contract.md |
| 4 | `3-4-command-lifecycle-ui` | done | `story-command-lifecycle-ui-plan.md` ← 3-4-command-lifecycle-ui.md |
| 5 | `3-5-bind-the-polling-coordinator-to-the-eventstore-status-endpoi` | done | `story-bind-the-polling-coordinator-to-the-eventstore-status-endpoi-plan.md` ← 3-5-bind-the-polling-coordinator-to-the-eventstore-status-endpoint.md |
| 6 | `3-6-apply-confirming-degraded-and-polling-budgets` | done | `story-apply-confirming-degraded-and-polling-budgets-plan.md` ← 3-6-apply-confirming-degraded-and-polling-budgets.md |

### Epic 4 — Safe & Concurrent Command Execution

`initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `4-1-destructive-command-confirmation` | done | `story-destructive-command-confirmation-plan.md` ← 4-1-destructive-command-confirmation.md |
| 2 | `4-2-unsaved-form-abandonment-guard` | done | `story-unsaved-form-abandonment-guard-plan.md` ← 4-2-unsaved-form-abandonment-guard.md |
| 3 | `4-3-one-at-a-time-execution-policy-fc-cnc` | done | `story-one-at-a-time-execution-policy-fc-cnc-plan.md` ← 4-3-one-at-a-time-execution-policy-fc-cnc.md |
| 4 | `4-4-policy-gated-command-authorization` | done | `story-policy-gated-command-authorization-plan.md` ← 4-4-policy-gated-command-authorization.md |
| 5 | `4-5-retry-and-degraded-state-handling` | done | `story-retry-and-degraded-state-handling-plan.md` ← 4-5-retry-and-degraded-state-handling.md |

### Epic 5 — AI-Agent (MCP) Surface

`initiative-frontcomposer/tickets/epic-ai-agent-mcp-surface` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `5-1-expose-generated-commands-as-mcp-tools` | done | `story-expose-generated-commands-as-mcp-tools-plan.md` ← 5-1-expose-generated-commands-as-mcp-tools.md |
| 2 | `5-2-lifecycle-subscription-tool` | done | `story-lifecycle-subscription-tool-plan.md` ← 5-2-lifecycle-subscription-tool.md |
| 3 | `5-3-projection-and-skill-corpus-resources` | done | `story-projection-and-skill-corpus-resources-plan.md` ← 5-3-projection-and-skill-corpus-resources.md |
| 4 | `5-4-fail-closed-security-gates` | done | `story-fail-closed-security-gates-plan.md` ← 5-4-fail-closed-security-gates.md |
| 5 | `5-5-schema-fingerprint-negotiation` | done | `story-schema-fingerprint-negotiation-plan.md` ← 5-5-schema-fingerprint-negotiation.md |

### Epic 6 — Customization & Extensibility

`initiative-frontcomposer/tickets/epic-customization-extensibility` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `6-1-level-2-projectiontemplate-overrides` | done | `story-level-2-projectiontemplate-overrides-plan.md` ← 6-1-level-2-projectiontemplate-overrides.md |
| 2 | `6-2-level-3-field-slot-overrides` | done | `story-level-3-field-slot-overrides-plan.md` ← 6-2-level-3-field-slot-overrides.md |
| 3 | `6-3-level-4-full-view-overrides` | done | `story-level-4-full-view-overrides-plan.md` ← 6-3-level-4-full-view-overrides.md |
| 4 | `6-4-override-accessibility-safety-diagnostics` | done | `story-override-accessibility-safety-diagnostics-plan.md` ← 6-4-override-accessibility-safety-diagnostics.md |

### Epic 7 — Authoring Tooling & Drift Safety

`initiative-frontcomposer/tickets/epic-authoring-tooling-drift-safety` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `7-1-frontcomposer-inspect` | done | `story-frontcomposer-inspect-plan.md` ← 7-1-frontcomposer-inspect.md |
| 2 | `7-2-frontcomposer-migrate` | done | `story-frontcomposer-migrate-plan.md` ← 7-2-frontcomposer-migrate.md |
| 3 | `7-3-surface-the-hfc-diagnostic-catalog` | done | `story-surface-the-hfc-diagnostic-catalog-plan.md` ← 7-3-surface-the-hfc-diagnostic-catalog.md |
| 4 | `7-4-opt-in-drift-detection-vs-a-baseline` | done | `story-opt-in-drift-detection-vs-a-baseline-plan.md` ← 7-4-opt-in-drift-detection-vs-a-baseline.md |
| 5 | `7-5-testing-library-bunit-host-and-deterministic-fakes` | done | `story-testing-library-bunit-host-and-deterministic-fakes-plan.md` ← 7-5-testing-library-bunit-host-and-deterministic-fakes.md |

### Epic 8 — Aspire-grade Visual Refresh *(post-MVP chrome parity)*

`initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `8-1-neutral-header-chrome-footer-framing-minor-ship-first` | done | `story-neutral-header-chrome-footer-framing-minor-ship-first-plan.md` ← 8-1-neutral-header-chrome-and-footer-framing.md |
| 2 | `8-2-accent-as-thread-policy-regression-guard` | done | `story-accent-as-thread-policy-regression-guard-plan.md` ← 8-2-accent-as-thread-policy-and-regression-guard.md |
| 3 | `8-3-brand-logo-cell-in-header-start` | done | `story-brand-logo-cell-in-header-start-plan.md` ← 8-3-brand-logo-cell-in-header-start.md |
| 4 | `8-4-compact-default-density-grid-polish` | done | `story-compact-default-density-grid-polish-plan.md` ← 8-4-compact-default-density-and-grid-polish.md |
| 5 | `8-5-icon-label-navigation-rail-projection-flyout` | done | `story-icon-label-navigation-rail-projection-flyout-plan.md` ← 8-5-icon-label-navigation-rail-and-projection-flyout.md |
| 6 | `8-6-reusable-fcpagetoolbar` | done | `story-reusable-fcpagetoolbar-plan.md` ← 8-6-reusable-fcpagetoolbar.md |
| 7 | `8-7-status-as-colored-icon-ux-dr2-amendment` | done | `story-status-as-colored-icon-ux-dr2-amendment-plan.md` ← 8-7-status-as-colored-icon.md |

### Epic 9 — Fresh-Row Producer and Row Identity *(post-MVP follow-up)*

`initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `9-1-fc-nip-row-identity-producer-decision-record` | done | `story-fc-nip-row-identity-producer-decision-record-plan.md` ← 9-1-confirm-the-fc-nip-row-identity-producer-contract.md |
| 2 | `9-2-wire-fcnewitemindicator-producer-and-generated-grid-consumer` | done | `story-wire-fcnewitemindicator-producer-and-generated-grid-consumer-plan.md` ← 9-2-wire-fcnewitemindicator-producer-and-generated-grid-consumer.md |
| 3 | `9-3-define-explicit-command-target-identity` | done | `story-define-explicit-command-target-identity-plan.md` ← spec-9-3-define-explicit-command-target-identity.md |
| 4 | `9-4-converge-terminal-outcomes-on-one-producer-boundary` | done | `story-converge-terminal-outcomes-on-one-producer-boundary-plan.md` ← spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md |
| 5 | `9-5-make-indicator-state-observable-and-scope-safe` | done | `story-make-indicator-state-observable-and-scope-safe-plan.md` ← spec-9-5-make-indicator-state-observable-and-scope-safe.md |
| 6 | `9-6-enforce-atomic-per-row-first-wins` | done | `story-enforce-atomic-per-row-first-wins-plan.md` ← spec-9-6-enforce-atomic-per-row-first-wins.md |
| 7 | `9-7-add-story-id-and-commit-scope-evidence` | done | `story-add-story-id-and-commit-scope-evidence-plan.md` ← spec-9-7-add-story-id-and-commit-scope-evidence.md |
| 8 | `9-8-prove-composed-and-live-epic-9-acceptance` | done | `story-prove-composed-and-live-epic-9-acceptance-plan.md` ← spec-9-8-prove-composed-and-live-epic-9-acceptance.md |

### Epic 10 — Tooling Governance Follow-Through

`initiative-frontcomposer/tickets/epic-tooling-governance-follow-through` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `10-1-mechanical-story-evidence-reconciliation` | done | `story-mechanical-story-evidence-reconciliation-plan.md` ← 10-1-mechanical-story-evidence-reconciliation.md |
| 2 | `10-2-adopter-facing-historical-label-cleanup` | done | `story-adopter-facing-historical-label-cleanup-plan.md` ← 10-2-adopter-facing-historical-label-cleanup.md |
| 3 | `10-3-cli-text-output-parity-guard` | done | `story-cli-text-output-parity-guard-plan.md` ← 10-3-cli-text-output-parity-guard.md |
| 4 | `10-4-hfcm9002-production-emission-decision` | done | `story-hfcm9002-production-emission-decision-plan.md` ← 10-4-hfcm9002-production-emission-decision.md |
| 5 | `10-5-testing-evidence-redaction-default-lane-guard` | done | `story-testing-evidence-redaction-default-lane-guard-plan.md` ← 10-5-testing-evidence-redaction-default-lane-guard.md |

### Epic 11 — Release Readiness Remediation Program *(post-MVP quality hardening)*

`initiative-frontcomposer/tickets/epic-release-readiness-remediation-program` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 0 | `11-0-command-projection-route-contract-decision-gate` | done | `story-command-projection-route-contract-decision-gate-plan.md` ← 11-0-command-projection-route-contract-decision-gate.md |
| 1 | `11-1-token-lifecycle-and-circuit-safe-eventstore-auth` | done | `story-token-lifecycle-and-circuit-safe-eventstore-auth-plan.md` ← 11-1-token-lifecycle-and-circuit-safe-eventstore-auth.md |
| 2 | `11-2-projection-realtime-resilience` | done | `story-projection-realtime-resilience-plan.md` ← spec-11-2-projection-realtime-resilience.md |
| 3 | `11-3-mcp-cross-request-lifecycle-and-operability` | done | `story-mcp-cross-request-lifecycle-and-operability-plan.md` ← spec-11-3-mcp-cross-request-lifecycle-and-operability.md |
| 4 | `11-4-security-validation-hardening` | done | `story-security-validation-hardening-plan.md` ← spec-11-4-security-validation-hardening.md |
| 5 | `11-5-dead-css-remediation-and-visual-conformance-guards` | done | `story-dead-css-remediation-and-visual-conformance-guards-plan.md` ← 11-5-dead-css-remediation-and-visual-conformance-guards.md and 1 prior |
| 6 | `11-6-testing-harness-failure-modes` | done | `story-testing-harness-failure-modes-plan.md` ← 11-6-testing-harness-failure-modes.md |
| 7 | `11-7-command-projection-route-contract-implementation` | done | `story-command-projection-route-contract-implementation-plan.md` ← spec-11-7-command-projection-route-contract-implementation.md |
| 8 | `11-8-contracts-kernel-split-decision-and-compatibility-plan` | done | `story-contracts-kernel-split-decision-and-compatibility-plan-plan.md` ← Minimal plan, no numbered build record |
| 11 | `11-11-create-contracts-ui-assembly-and-migrate-blazor-rendering-su` | done | `story-create-contracts-ui-assembly-and-migrate-blazor-rendering-su-plan.md` ← 11-11-create-contracts-ui-assembly-and-migrate-blazor-rendering-surface.md and 1 prior |
| 12 | `11-12-relocate-runtime-and-testing-owned-types-out-of-contracts` | done | `story-relocate-runtime-and-testing-owned-types-out-of-contracts-plan.md` ← spec-11-12-relocate-runtime-and-testing-owned-types-out-of-contracts.md |
| 13 | `11-13-decompose-queryrequest-through-the-hfc0001-migration-path` | done | `story-decompose-queryrequest-through-the-hfc0001-migration-path-plan.md` ← spec-11-13-decompose-queryrequest-through-hfc0001-migration-path.md |
| 14 | `11-14-update-architecture-project-context-ux-trace-and-package-com` | done | `story-update-architecture-project-context-ux-trace-and-package-com-plan.md` ← 11-14-update-architecture-context-ux-and-package-compat-docs.md |
| 9 | `11-9-shell-layering-declaration-and-route-label-relocation` | done | `story-shell-layering-declaration-and-route-label-relocation-plan.md` ← spec-11-9-shell-layering-declaration-and-route-label-relocation.md |
| 15 | `11-15-storage-scope-and-snapshot-publisher-consolidation` | done | `story-storage-scope-and-snapshot-publisher-consolidation-plan.md` ← 11-15-storage-scope-and-snapshot-publisher-consolidation.md and 1 prior |
| 16 | `11-16-fatal-hydration-json-and-generated-literal-helper-consolidat` | done | `story-fatal-hydration-json-and-generated-literal-helper-consolidat-plan.md` ← 11-16-fatal-hydration-json-and-generated-literal-helper-consolidation.md and 1 prior |
| 17a | `11-17-cli-package-split` | done | `story-cli-package-split-plan.md` ← 11-17-cli-package-split.md |
| 17b | `11-17-sourcetools-package-split` | done | `story-sourcetools-package-split-plan.md` ← 11-17-sourcetools-package-split.md |
| 17c | `11-17-mcp-runtime-split-and-benchmark-relocation` | done | `story-mcp-runtime-split-and-benchmark-relocation-plan.md` ← 11-17-mcp-runtime-split-and-benchmark-relocation.md |
| 17d | `11-17-shell-bundle-split` | done | `story-shell-bundle-split-plan.md` ← spec-11-17-align-shell-catalog-policy-with-builds.md and 1 prior |
| 18a | `11-18-fail-closed-security-log-sites` | done | `story-fail-closed-security-log-sites-plan.md` ← 11-18-fail-closed-security-log-sites.md |
| 18b | `11-18-warning-and-above-log-sites` | done | `story-warning-and-above-log-sites-plan.md` ← 11-18-warning-and-above-log-sites.md |
| 18c | `11-18-hot-path-log-sites` | done | `story-hot-path-log-sites-plan.md` ← 11-18-hot-path-log-sites.md |
| 19a | `11-19-doc-comment-enforcement-realignment` | done | `story-doc-comment-enforcement-realignment-plan.md` ← 11-19-doc-comment-enforcement-realignment.md |
| 19b | `11-19-apphost-nuget-audit-suppression` | done | `story-apphost-nuget-audit-suppression-plan.md` ← 11-19-apphost-nuget-audit-suppression.md |
| 19c | `11-19-localization-and-identifier-alignment` | done | `story-localization-and-identifier-alignment-plan.md` ← 11-19-localization-and-identifier-alignment.md |
| 19d | `11-19-analyzer-elevation-decision` | done | `story-analyzer-elevation-decision-plan.md` ← 11-19-analyzer-elevation-decision.md |
| 20 | `11-20-recommended-analyzer-policy-and-exception-ledger` | done | `story-recommended-analyzer-policy-and-exception-ledger-plan.md` ← 11-20-recommended-analyzer-policy-and-exception-ledger.md |
| 21 | `11-21-recommended-analyzer-product-and-generator-burn-down` | done | `story-recommended-analyzer-product-and-generator-burn-down-plan.md` ← 11-21-recommended-analyzer-product-and-generator-burndown.md |
| 22 | `11-22-recommended-analyzer-test-and-sample-burn-down` | done | `story-recommended-analyzer-test-and-sample-burn-down-plan.md` ← 11-22-recommended-analyzer-test-and-sample-burndown.md and 1 prior |
| 23 | `11-23-recommended-analyzer-repository-activation` | done | `story-recommended-analyzer-repository-activation-plan.md` ← 11-23-recommended-analyzer-repository-activation.md and 1 prior |
| 24 | `11-24-adopt-the-owner-approved-eventstore-runtime-identity` | done | `story-adopt-the-owner-approved-eventstore-runtime-identity-plan.md` ← spec-11-24-adopt-the-owner-approved-eventstore-runtime-identity.md |
| 25 | `11-25-current-eventstore-release-identity-and-evidence` | done | `story-current-eventstore-release-identity-and-evidence-plan.md` ← spec-11-25-current-eventstore-release-identity-and-evidence.md and 1 prior |
| 26 | `11-26-analyzer-identifier-inventory-reconciliation` | done | `story-analyzer-identifier-inventory-reconciliation-plan.md` ← spec-11-26-analyzer-identifier-inventory-reconciliation.md |
| 27 | `11-27-generated-command-route-acceptance-locator` | done | `story-generated-command-route-acceptance-locator-plan.md` ← spec-11-27-generated-command-route-acceptance-locator.md |
| 28 | `11-28-fc-nip-semantic-fixture-alignment` | done | `story-fc-nip-semantic-fixture-alignment-plan.md` ← spec-11-28-fc-nip-semantic-fixture-alignment.md |
| 29 | `11-29-fallback-refresh-and-view-registration-correctness` | done | `story-fallback-refresh-and-view-registration-correctness-plan.md` ← spec-11-29-fallback-refresh-and-view-registration-correctness.md |
| 30 | `11-30-testing-and-mcp-boundary-hardening` | done | `story-testing-and-mcp-boundary-hardening-plan.md` ← spec-11-30-testing-and-mcp-boundary-hardening.md |
| 31 | `11-31-canonical-correlation-pseudonymization` | done | `story-canonical-correlation-pseudonymization-plan.md` ← spec-11-31-canonical-correlation-pseudonymization.md |
| 32 | `11-32-epic-11-artifact-integrity-enforcement` | done | `story-epic-11-artifact-integrity-enforcement-plan.md` ← spec-11-32-epic-11-artifact-integrity-enforcement.md |

### Epic 12 — Adopters Launch an Operations-Ready Domain Shell

`initiative-frontcomposer/tickets/epic-adopters-launch-an-operations-ready-domain-shell` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `12-1-i-adopt-kit-1-publish-a-deterministic-three-call-adopter-pro` | done | `story-i-adopt-kit-1-publish-a-deterministic-three-call-adopter-pro-plan.md` ← spec-12-1-i-adopter-proof-kit.md |
| 2 | `12-2-a-adopt-app-1-conditional-select-a-substitute-adopter` | done | `story-a-adopt-app-1-conditional-select-a-substitute-adopter-plan.md` ← spec-12-2-select-a-substitute-adopter.md |

### Epic 13 — Operators Trust Tenant-Scoped Data and Command Outcomes

`initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `13-1-i-ten-scope-1-prove-tenant-safe-operator-state-end-to-end` | done | `story-i-ten-scope-1-prove-tenant-safe-operator-state-end-to-end-plan.md` ← spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md |
| 2 | `13-2-i-ux-a-make-shell-navigation-and-route-focus-deterministic` | done | `story-i-ux-a-make-shell-navigation-and-route-focus-deterministic-plan.md` ← spec-13-2-make-shell-navigation-and-route-focus-deterministic.md |
| 3 | `13-3-i-ux-b-preserve-focus-and-input-through-command-safety-outco` | done | `story-i-ux-b-preserve-focus-and-input-through-command-safety-outco-plan.md` ← spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md |
| 4 | `13-4-i-ux-c-announce-projection-and-command-state-without-noise` | done | `story-i-ux-c-announce-projection-and-command-state-without-noise-plan.md` ← spec-13-4-announce-projection-and-command-state-without-noise.md |
| 5 | `13-5-i-ux-d-preserve-fresh-row-meaning-across-visual-and-data-cha` | done | `story-i-ux-d-preserve-fresh-row-meaning-across-visual-and-data-cha-plan.md` ← spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md |
| 6 | `13-6-i-ux-e-verify-responsive-and-assistive-accessibility` | done | `story-i-ux-e-verify-responsive-and-assistive-accessibility-plan.md` ← spec-13-6-verify-responsive-and-assistive-accessibility.md and 20 prior |
| 7 | `13-7-i-ux-f-provide-reusable-ux-assertions-for-adopters` | done | `story-i-ux-f-provide-reusable-ux-assertions-for-adopters-plan.md` ← spec-13-7-provide-reusable-ux-assertions-for-adopters.md and 1 prior |
| 8 | `13-8-a-e9-app-1-accept-the-completed-fresh-row-live-proof` | done | `story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md` ← spec-13-8-accept-the-completed-fresh-row-live-proof.md |
| 9 | `13-9-a-fluent-app-1-decide-the-exact-fluent-ui-v5-posture` | done | `story-a-fluent-app-1-decide-the-exact-fluent-ui-v5-posture-plan.md` ← spec-13-9-decide-the-exact-fluent-ui-v5-posture.md |

### Epic 14 — AI Integrators Expose Domain Operations Safely

`initiative-frontcomposer/tickets/epic-ai-integrators-expose-domain-operations-safely` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `14-1-i-mcp-sec-1-enforce-production-mcp-authorization-composition` | done | `story-i-mcp-sec-1-enforce-production-mcp-authorization-composition-plan.md` ← Minimal plan, no numbered build record |
| 2 | `14-2-i-mcp-sec-2-prove-mcp-leak-and-oracle-resistance` | done | `story-i-mcp-sec-2-prove-mcp-leak-and-oracle-resistance-plan.md` ← Minimal plan, no numbered build record |
| 3 | `14-3-a-mcp-app-1-record-independent-mcp-security-acceptance` | done | `story-a-mcp-app-1-record-independent-mcp-security-acceptance-plan.md` ← Minimal plan, no numbered build record |

### Epic 15 — Maintainers Evolve FrontComposer Without Contract Drift

`initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift` (done).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `15-1-i-plan-int-2-restore-current-artifact-integrity-validation` | done | `story-i-plan-int-2-restore-current-artifact-integrity-validation-plan.md` ← spec-15-1-restore-current-artifact-integrity-validation.md |
| 2 | `15-2-i-doc-a-reconcile-component-and-page-pattern-documentation` | done | `story-i-doc-a-reconcile-component-and-page-pattern-documentation-plan.md` ← spec-15-2-reconcile-component-and-page-pattern-documentation.md |
| 3 | `15-3-i-doc-b-align-migration-and-classification-guidance` | done | `story-i-doc-b-align-migration-and-classification-guidance-plan.md` ← spec-15-3-align-migration-and-classification-guidance.md |
| 4 | `15-4-i-doc-c-correct-the-fluent-ui-v5-contingency-identity` | done | `story-i-doc-c-correct-the-fluent-ui-v5-contingency-identity-plan.md` ← spec-15-4-correct-the-fluent-ui-v5-contingency-identity-2.md and 1 prior |
| 5 | `15-5-i-rel-base-1-reconcile-the-published-compatibility-baseline` | done | `story-i-rel-base-1-reconcile-the-published-compatibility-baseline-plan.md` ← spec-15-5-advance-the-published-baseline-to-4-7-2.md and 6 prior |
| 6 | `15-6-external-browser-artifacts-and-bounded-accessibility-receipt` | done | `story-external-browser-artifacts-and-bounded-accessibility-receipt-plan.md` ← Minimal plan, no numbered build record |
| 7 | `15-7-retire-bulky-browser-evidence` | done | `story-retire-bulky-browser-evidence-plan.md` ← Minimal plan, no numbered build record |

### Epic 16 — Maintainers Verify and Approve Exact Runtime Compatibility

`initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility` (in-progress).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `16-1-i-evt-id-1-capture-the-current-eventstore-runtime-tuple` | done | `story-i-evt-id-1-capture-the-current-eventstore-runtime-tuple-plan.md` ← spec-16-1-capture-the-current-eventstore-runtime-tuple.md |
| 2 | `16-2-a-evt-xfer-1-conditional-transfer-migration-approval-ownersh` | done | `story-a-evt-xfer-1-conditional-transfer-migration-approval-ownersh-plan.md` ← spec-16-2-transfer-migration-approval-ownership-explicitly.md |
| 3 | `16-3-a-evt-app-1-approve-or-reject-the-exact-runtime-migration` | in-progress | `story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` ← spec-16-3-approve-or-reject-the-exact-runtime-migration.md |

### Epic 17 — Release Owners Establish Safe Publication and Trustworthy Release Records

`initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records` (in-progress).

| Entry | Original tracker key | v7 status | Planned record |
| --- | --- | --- | --- |
| 1 | `17-1-i-gov-src-1-reconcile-publication-governance-sources` | done | `story-i-gov-src-1-reconcile-publication-governance-sources-plan.md` ← spec-17-1-reconcile-publication-governance-sources.md |
| 2 | `17-2-i-gov-i-publish-and-exercise-the-release-incident-runbook` | in-review | `story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md` ← spec-17-2-publish-and-exercise-the-release-incident-runbook.md |
| 3 | `17-3-i-gov-b-select-the-accepted-split-publication-topology` | backlog | Entry only |
| 4 | `17-4-i-gov-c-remove-publication-authority-from-candidate-executio` | backlog | Entry only |
| 5 | `17-5-i-gov-d-produce-an-authenticated-run-bound-publication-candi` | backlog | Entry only |
| 6 | `17-6-i-gov-e-validate-handoff-v3-and-typed-append-only-attempt-st` | backlog | Entry only |
| 7 | `17-7-i-gov-f-publish-with-candidate-free-pinned-code` | backlog | Entry only |
| 8 | `17-8-i-gov-g-pin-post-release-verification-and-preserve-incident` | backlog | Entry only |
| 9 | `17-9-i-gov-h-reject-ambiguous-publication-asset-names` | backlog | Entry only |
| 10 | `17-10-a-gov-j-revalidate-gov-1-on-one-unchanged-candidate` | backlog | Entry only |
| 11 | `17-11-a-gov-accept-1-accept-the-publication-boundary-and-incident` | backlog | Entry only |
| 12 | `17-12-a-gov-accept-2-accept-reconciled-governance-sources` | backlog | Entry only |
| 13 | `17-13-a-rel-ledger-1-accept-the-release-ledger-state-model` | backlog | Entry only |
| 14 | `17-14-i-rel-ledger-2-complete-evidence-backed-release-ledger-rows` | backlog | Entry only |
| 15 | `17-15-a-rel-a3-app-1-decide-the-sample-host-container-boundary` | backlog | Entry only |
| 16 | `17-16-a-prd-app-1-record-final-product-readiness` | backlog | Entry only |
| 17 | `17-17-i-fix-navigation-status-labels-and-pending-command-text` | backlog | Entry only |
| 18 | `17-18-i-show-terminal-projection-disconnection-truthfully` | backlog | Entry only |

### Preliminary baseline triage

- Tracked non-backlog IDs with no numbered build record (6) — 11.8, 14.1, 14.2, 14.3, 15.6, 15.7.
- IDs with no explicit hex baseline in the primary record (11) — 7.1, 11.0, 11.8, 11.15, 11.26, 11.27, 14.1, 14.2, 14.3, 15.6, 15.7. Inspect supporting evidence before declaring a baseline missing.
- Plans with multiple source records (12) — 11.5, 11.11, 11.15, 11.16, 11.17d, 11.22, 11.23, 11.25, 13.6, 13.7, 15.4, 15.5. Each prior original is accounted for below.

## Appendix B — Complete source file disposition

547 move and 368 stay, for all 915 backed-up output files. All paths are relative to `_bmad-output/`. “Same” means left in place. New envelopes, TOML, routers and minimal plans are additional.

| Source | Destination | Treatment |
| --- | --- | --- |
| `contracts/analyzer-elevation-decision-2026-07-16.md` | Same | Not claimed by Method migration |
| `contracts/analyzer-policy-exception-ledger-v1.json` | Same | Not claimed by Method migration |
| `contracts/fc-2-0-release-version-decision-2026-07-11.md` | Same | Not claimed by Method migration |
| `contracts/fc-4-0-mcp-benchmark-removal-release-version-decision-2026-07-14.md` | Same | Not claimed by Method migration |
| `contracts/fc-a11y-accessibility-primitives-2026-06-03.md` | Same | Not claimed by Method migration |
| `contracts/fc-auth-policy-gated-command-authorization-2026-06-04.md` | Same | Not claimed by Method migration |
| `contracts/fc-cli-inspect-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-cli-migrate-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-cmd-command-budget-contract-2026-06-04.md` | Same | Not claimed by Method migration |
| `contracts/fc-cmd-eventstore-status-endpoint-contract-2026-06-04.md` | Same | Not claimed by Method migration |
| `contracts/fc-cmd-pending-identity-correlation-contract-2026-06-04.md` | Same | Not claimed by Method migration |
| `contracts/fc-cmd-retry-degraded-state-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-cnc-one-at-a-time-execution-policy-2026-06-04.md` | Same | Not claimed by Method migration |
| `contracts/fc-contracts-kernel-split-compatibility-plan-2026-07-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-cust-level3-field-slot-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-cust-level4-full-view-override-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-cust-override-accessibility-diagnostics-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-cust-override-resolution-and-level2-template-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-diagnostics-catalog-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-doc-component-documentation-2026-06-03.md` | Same | Not claimed by Method migration |
| `contracts/fc-drift-detection-baseline-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-ia-1-module-tab-ia-decision-2026-07-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-l10n-shell-string-ownership-2026-06-03.md` | Same | Not claimed by Method migration |
| `contracts/fc-lst-dtl-aggregate-page-contract-2026-06-21.md` | Same | Not claimed by Method migration |
| `contracts/fc-lyt-page-layout-2026-06-03.md` | Same | Not claimed by Method migration |
| `contracts/fc-mcp-command-tool-invocation-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-mcp-fail-closed-security-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-mcp-lifecycle-subscription-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-mcp-resources-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-mcp-schema-fingerprint-negotiation-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-nip-command-target-identity-contract-2026-08-12.md` | Same | Not claimed by Method migration |
| `contracts/fc-nip-row-identity-producer-contract-2026-07-04.md` | Same | Not claimed by Method migration |
| `contracts/fc-route-generated-command-route-contract-2026-07-05.md` | Same | Not claimed by Method migration |
| `contracts/fc-settings-persistence-2026-06-03.md` | Same | Not claimed by Method migration |
| `contracts/fc-tbl-table-api-contract-2026-06-04.md` | Same | Not claimed by Method migration |
| `contracts/fc-testing-library-host-contract-2026-06-05.md` | Same | Not claimed by Method migration |
| `contracts/hfcm9002-production-emission-decision-2026-07-05.md` | Same | Not claimed by Method migration |
| `contracts/shared-catalog-dependency-governance-2026-07-19.md` | Same | Not claimed by Method migration |
| `implementation-artifacts/.11-17d-group2-review.diff` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/.11-17d-group2-review.diff` | Move evidence to identified epic or initiative |
| `implementation-artifacts/.11-17d-group3-auditor-context.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/.11-17d-group3-auditor-context.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/.11-17d-group3-review.diff` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/.11-17d-group3-review.diff` | Move evidence to identified epic or initiative |
| `implementation-artifacts/.11-17d-group4-auditor-context.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/.11-17d-group4-auditor-context.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/.11-17d-group4-review.diff` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/.11-17d-group4-review.diff` | Move evidence to identified epic or initiative |
| `implementation-artifacts/.build-rel-1-review.diff` | `initiative-frontcomposer/legacy-evidence/.build-rel-1-review.diff` | Move evidence to identified epic or initiative |
| `implementation-artifacts/.rel-3-review.diff` | `initiative-frontcomposer/legacy-evidence/.rel-3-review.diff` | Move evidence to identified epic or initiative |
| `implementation-artifacts/1-0-shell-integration-spike-verify-the-bootstrap-table-apis.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/tickets/story-shell-integration-spike-verify-the-bootstrap-table-apis-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/1-1-bootstrap-a-minimal-bootable-shell.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/tickets/story-bootstrap-a-minimal-bootable-shell-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/1-2-confirm-and-apply-the-fc-lyt-page-layout-contract.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/tickets/story-confirm-and-apply-the-fc-lyt-page-layout-contract-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/1-3-establish-fc-a11y-accessibility-primitives-as-a-ready-gate.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/tickets/story-establish-fc-a11y-accessibility-primitives-as-a-ready-gate-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/1-4-establish-fc-l10n-shell-string-ownership.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/tickets/story-establish-fc-l10n-shell-string-ownership-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/1-5-produce-the-fc-doc-component-documentation-contract.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/tickets/story-produce-the-fc-doc-component-documentation-contract-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/1-6-theme-density-and-settings-persistence.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/tickets/story-theme-density-and-settings-persistence-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/10-1-mechanical-story-evidence-reconciliation.md` | `initiative-frontcomposer/tickets/epic-tooling-governance-follow-through/tickets/story-mechanical-story-evidence-reconciliation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/10-2-adopter-facing-historical-label-cleanup.md` | `initiative-frontcomposer/tickets/epic-tooling-governance-follow-through/tickets/story-adopter-facing-historical-label-cleanup-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/10-3-cli-text-output-parity-guard.md` | `initiative-frontcomposer/tickets/epic-tooling-governance-follow-through/tickets/story-cli-text-output-parity-guard-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/10-4-hfcm9002-production-emission-decision.md` | `initiative-frontcomposer/tickets/epic-tooling-governance-follow-through/tickets/story-hfcm9002-production-emission-decision-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/10-5-testing-evidence-redaction-default-lane-guard.md` | `initiative-frontcomposer/tickets/epic-tooling-governance-follow-through/tickets/story-testing-evidence-redaction-default-lane-guard-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-0-command-projection-route-contract-decision-gate.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-command-projection-route-contract-decision-gate-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-1-token-lifecycle-and-circuit-safe-eventstore-auth.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-token-lifecycle-and-circuit-safe-eventstore-auth-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-11-create-contracts-ui-assembly-and-migrate-blazor-rendering-surface.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-create-contracts-ui-assembly-and-migrate-blazor-rendering-su-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-14-update-architecture-context-ux-and-package-compat-docs.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-update-architecture-project-context-ux-trace-and-package-com-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-15-storage-scope-and-snapshot-publisher-consolidation.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-storage-scope-and-snapshot-publisher-consolidation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-16-fatal-hydration-json-and-generated-literal-helper-consolidation.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-fatal-hydration-json-and-generated-literal-helper-consolidat-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-16-hydration-state-compatibility-evidence.md` | `initiative-frontcomposer/archive-v6/build-records/11-16-hydration-state-compatibility-evidence.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/11-17-cli-package-split.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-cli-package-split-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-17-mcp-runtime-split-and-benchmark-relocation.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-mcp-runtime-split-and-benchmark-relocation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-17-shell-bundle-split.md` | `initiative-frontcomposer/archive-v6/build-records/11-17-shell-bundle-split.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/11-17-sourcetools-package-split.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-sourcetools-package-split-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-18-fail-closed-security-log-sites.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-fail-closed-security-log-sites-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-18-hot-path-log-sites.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-hot-path-log-sites-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-18-warning-and-above-log-sites.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-warning-and-above-log-sites-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-19-analyzer-elevation-decision.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-analyzer-elevation-decision-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-19-apphost-nuget-audit-suppression.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-apphost-nuget-audit-suppression-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-19-doc-comment-enforcement-realignment.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-doc-comment-enforcement-realignment-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-19-localization-and-identifier-alignment.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-localization-and-identifier-alignment-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-20-recommended-analyzer-policy-and-exception-ledger.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-recommended-analyzer-policy-and-exception-ledger-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-21-recommended-analyzer-product-and-generator-burndown.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-recommended-analyzer-product-and-generator-burn-down-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-22-recommended-analyzer-test-and-sample-burndown.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-recommended-analyzer-test-and-sample-burn-down-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-23-recommended-analyzer-repository-activation.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-recommended-analyzer-repository-activation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-5-dead-css-remediation-and-visual-conformance-guards.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-dead-css-remediation-and-visual-conformance-guards-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/11-6-testing-harness-failure-modes.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-testing-harness-failure-modes-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/13-6-accessibility-result.md` | `initiative-frontcomposer/archive-v6/build-records/13-6-accessibility-result.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/13-6-canonical-platform-provenance-amendment.md` | `initiative-frontcomposer/archive-v6/build-records/13-6-canonical-platform-provenance-amendment.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/2-1-render-a-projection-from-a-projection-type.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/tickets/story-render-a-projection-from-a-projection-type-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/2-2-registry-driven-navigation-and-home-directory.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/tickets/story-registry-driven-navigation-and-home-directory-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/2-3-datagrid-filtering-status-and-empty-loading-states.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/tickets/story-datagrid-filtering-status-and-empty-loading-states-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/2-4-accessible-expand-in-row-detail.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/tickets/story-accessible-expand-in-row-detail-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/2-5-column-prioritization-for-wide-projections.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/tickets/story-column-prioritization-for-wide-projections-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/2-6-live-projection-updates-with-reconnect-reconciliation.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/tickets/story-live-projection-updates-with-reconnect-reconciliation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/2-7-command-palette-discovery-and-global-search.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/tickets/story-command-palette-discovery-and-global-search-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/2-8-confirm-the-fc-tbl-table-api-contract.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/tickets/story-confirm-the-fc-tbl-table-api-contract-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/3-1-generate-a-command-form-from-a-command-type.md` | `initiative-frontcomposer/tickets/epic-command-authoring-lifecycle/tickets/story-generate-a-command-form-from-a-command-type-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/3-2-apply-the-density-rule-to-command-forms.md` | `initiative-frontcomposer/tickets/epic-command-authoring-lifecycle/tickets/story-apply-the-density-rule-to-command-forms-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/3-3-confirm-the-fc-cmd-pending-identity-and-correlation-contract.md` | `initiative-frontcomposer/tickets/epic-command-authoring-lifecycle/tickets/story-confirm-the-fc-cmd-pending-identity-and-correlation-contract-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/3-4-command-lifecycle-ui.md` | `initiative-frontcomposer/tickets/epic-command-authoring-lifecycle/tickets/story-command-lifecycle-ui-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/3-5-bind-the-polling-coordinator-to-the-eventstore-status-endpoint.md` | `initiative-frontcomposer/tickets/epic-command-authoring-lifecycle/tickets/story-bind-the-polling-coordinator-to-the-eventstore-status-endpoi-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/3-6-apply-confirming-degraded-and-polling-budgets.md` | `initiative-frontcomposer/tickets/epic-command-authoring-lifecycle/tickets/story-apply-confirming-degraded-and-polling-budgets-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/4-1-destructive-command-confirmation.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/tickets/story-destructive-command-confirmation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/4-2-unsaved-form-abandonment-guard.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/tickets/story-unsaved-form-abandonment-guard-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/4-3-one-at-a-time-execution-policy-fc-cnc.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/tickets/story-one-at-a-time-execution-policy-fc-cnc-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/4-4-policy-gated-command-authorization.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/tickets/story-policy-gated-command-authorization-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/4-5-retry-and-degraded-state-handling.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/tickets/story-retry-and-degraded-state-handling-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/5-1-expose-generated-commands-as-mcp-tools.md` | `initiative-frontcomposer/tickets/epic-ai-agent-mcp-surface/tickets/story-expose-generated-commands-as-mcp-tools-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/5-2-lifecycle-subscription-tool.md` | `initiative-frontcomposer/tickets/epic-ai-agent-mcp-surface/tickets/story-lifecycle-subscription-tool-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/5-3-projection-and-skill-corpus-resources.md` | `initiative-frontcomposer/tickets/epic-ai-agent-mcp-surface/tickets/story-projection-and-skill-corpus-resources-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/5-4-fail-closed-security-gates.md` | `initiative-frontcomposer/tickets/epic-ai-agent-mcp-surface/tickets/story-fail-closed-security-gates-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/5-5-schema-fingerprint-negotiation.md` | `initiative-frontcomposer/tickets/epic-ai-agent-mcp-surface/tickets/story-schema-fingerprint-negotiation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/6-1-level-2-projectiontemplate-overrides.md` | `initiative-frontcomposer/tickets/epic-customization-extensibility/tickets/story-level-2-projectiontemplate-overrides-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/6-2-level-3-field-slot-overrides.md` | `initiative-frontcomposer/tickets/epic-customization-extensibility/tickets/story-level-3-field-slot-overrides-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/6-3-level-4-full-view-overrides.md` | `initiative-frontcomposer/tickets/epic-customization-extensibility/tickets/story-level-4-full-view-overrides-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/6-4-override-accessibility-safety-diagnostics.md` | `initiative-frontcomposer/tickets/epic-customization-extensibility/tickets/story-override-accessibility-safety-diagnostics-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/7-1-frontcomposer-inspect.md` | `initiative-frontcomposer/tickets/epic-authoring-tooling-drift-safety/tickets/story-frontcomposer-inspect-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/7-2-frontcomposer-migrate.md` | `initiative-frontcomposer/tickets/epic-authoring-tooling-drift-safety/tickets/story-frontcomposer-migrate-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/7-3-surface-the-hfc-diagnostic-catalog.md` | `initiative-frontcomposer/tickets/epic-authoring-tooling-drift-safety/tickets/story-surface-the-hfc-diagnostic-catalog-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/7-4-opt-in-drift-detection-vs-a-baseline.md` | `initiative-frontcomposer/tickets/epic-authoring-tooling-drift-safety/tickets/story-opt-in-drift-detection-vs-a-baseline-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/7-5-testing-library-bunit-host-and-deterministic-fakes.md` | `initiative-frontcomposer/tickets/epic-authoring-tooling-drift-safety/tickets/story-testing-library-bunit-host-and-deterministic-fakes-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/8-1-neutral-header-chrome-and-footer-framing.md` | `initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh/tickets/story-neutral-header-chrome-footer-framing-minor-ship-first-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/8-2-accent-as-thread-policy-and-regression-guard.md` | `initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh/tickets/story-accent-as-thread-policy-regression-guard-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/8-3-brand-logo-cell-in-header-start.md` | `initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh/tickets/story-brand-logo-cell-in-header-start-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/8-4-compact-default-density-and-grid-polish.md` | `initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh/tickets/story-compact-default-density-grid-polish-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/8-5-icon-label-navigation-rail-and-projection-flyout.md` | `initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh/tickets/story-icon-label-navigation-rail-projection-flyout-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/8-6-reusable-fcpagetoolbar.md` | `initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh/tickets/story-reusable-fcpagetoolbar-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/8-7-status-as-colored-icon.md` | `initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh/tickets/story-status-as-colored-icon-ux-dr2-amendment-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/9-1-confirm-the-fc-nip-row-identity-producer-contract.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-fc-nip-row-identity-producer-decision-record-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/9-2-wire-fcnewitemindicator-producer-and-generated-grid-consumer.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-wire-fcnewitemindicator-producer-and-generated-grid-consumer-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/bmad-build-auto-result-11-29-fallback-refresh-and-view-registration-correctness.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/bmad-build-auto-result-11-29-fallback-refresh-and-view-registration-correctness.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/bmad-build-auto-result-general-maintenance-001.md` | `initiative-frontcomposer/legacy-evidence/bmad-build-auto-result-general-maintenance-001.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/bmad-build-auto-result-pact-provider-reconciliation.md` | `initiative-frontcomposer/legacy-evidence/bmad-build-auto-result-pact-provider-reconciliation.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/bmad-build-auto-result-spec-11-23-recommended-analyze-01.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/bmad-build-auto-result-spec-11-23-recommended-analyze-01.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/bmad-dev-auto-result-11-1-token-lifecycle-and-circuit-safe-eventstore-auth.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/bmad-dev-auto-result-11-1-token-lifecycle-and-circuit-safe-eventstore-auth.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/bmad-dev-auto-result-11-11-create-contracts-ui-assembly-and-migrate-blazor-rendering-surface.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/bmad-dev-auto-result-11-11-create-contracts-ui-assembly-and-migrate-blazor-rendering-surface.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/bmad-dev-auto-result-11-16-fatal-hydration-json-and-generated-literal-helper-consolidation.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/bmad-dev-auto-result-11-16-fatal-hydration-json-and-generated-literal-helper-consolidation.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/bmad-dev-auto-result-11-3-mcp-cross-request-lifecycle-and-operability.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/bmad-dev-auto-result-11-3-mcp-cross-request-lifecycle-and-operability.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/bmad-dev-auto-result-11-6-testing-harness-failure-modes.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/legacy-evidence/bmad-dev-auto-result-11-6-testing-harness-failure-modes.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/browser-visual-ci-evidence-responsibilities.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/deferred-work-archive-2026-09.md` | Same | Keep ledger and archives with current file-size exception and consumers |
| `implementation-artifacts/deferred-work-archive.md` | Same | Keep ledger and archives with current file-size exception and consumers |
| `implementation-artifacts/deferred-work.md` | `initiative-frontcomposer/deferred-work.md` | Move ledger unchanged for separate compaction |
| `implementation-artifacts/doc-drift-sweep-checklist.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/epic-1-retro-2026-06-03.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/epic-shell-foundation-bootstrap-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-10-context.md` | `initiative-frontcomposer/archive-v6/epic-10-context.md` | Archive v6 tracking or context unchanged |
| `implementation-artifacts/epic-10-retro-2026-07-05.md` | `initiative-frontcomposer/tickets/epic-tooling-governance-follow-through/epic-tooling-governance-follow-through-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-11-context.md` | `initiative-frontcomposer/archive-v6/epic-11-context.md` | Archive v6 tracking or context unchanged |
| `implementation-artifacts/epic-11-retro-2026-09-10.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/epic-release-readiness-remediation-program-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-12-context.md` | `initiative-frontcomposer/archive-v6/epic-12-context.md` | Archive v6 tracking or context unchanged |
| `implementation-artifacts/epic-12-retro-2026-09-27.md` | `initiative-frontcomposer/tickets/epic-adopters-launch-an-operations-ready-domain-shell/epic-adopters-launch-an-operations-ready-domain-shell-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-13-context.md` | `initiative-frontcomposer/archive-v6/epic-13-context.md` | Archive v6 tracking or context unchanged |
| `implementation-artifacts/epic-13-retro-2026-10-22.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/epic-operators-trust-tenant-scoped-data-and-command-outcomes-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-14-retro-2026-11-06.md` | `initiative-frontcomposer/tickets/epic-ai-integrators-expose-domain-operations-safely/epic-ai-integrators-expose-domain-operations-safely-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-15-context.md` | `initiative-frontcomposer/archive-v6/epic-15-context.md` | Archive v6 tracking or context unchanged |
| `implementation-artifacts/epic-15-retro-2026-11-01.md` | `initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/epic-maintainers-evolve-frontcomposer-without-contract-drift-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-16-context.md` | `initiative-frontcomposer/archive-v6/epic-16-context.md` | Archive v6 tracking or context unchanged |
| `implementation-artifacts/epic-16-lineage-procedure-2026-11-15.md` | `initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/legacy-evidence/epic-16-lineage-procedure-2026-11-15.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/epic-17-context.md` | `initiative-frontcomposer/archive-v6/epic-17-context.md` | Archive v6 tracking or context unchanged |
| `implementation-artifacts/epic-2-retro-2026-06-04.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/epic-read-only-projection-experience-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-3-retro-2026-06-04.md` | `initiative-frontcomposer/tickets/epic-command-authoring-lifecycle/epic-command-authoring-lifecycle-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-4-retro-2026-06-05.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/epic-safe-concurrent-command-execution-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-5-retro-2026-06-05.md` | `initiative-frontcomposer/tickets/epic-ai-agent-mcp-surface/epic-ai-agent-mcp-surface-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-6-retro-2026-06-05.md` | `initiative-frontcomposer/tickets/epic-customization-extensibility/epic-customization-extensibility-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-7-retro-2026-06-05.md` | `initiative-frontcomposer/tickets/epic-authoring-tooling-drift-safety/epic-authoring-tooling-drift-safety-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-8-retro-2026-06-25.md` | `initiative-frontcomposer/tickets/epic-aspire-grade-visual-refresh/epic-aspire-grade-visual-refresh-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/epic-9-context.md` | `initiative-frontcomposer/archive-v6/epic-9-context.md` | Archive v6 tracking or context unchanged |
| `implementation-artifacts/epic-9-retro-2026-08-11.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/epic-fresh-row-producer-and-row-identity-retrospective.md` | Move retrospective with evidenced verdict and history |
| `implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/home-card-native-name-verification-2026-10-31.json` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/prompt-fc-nip-continuation-2026-07-12.md` | `initiative-frontcomposer/legacy-evidence/prompt-fc-nip-continuation-2026-07-12.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/rel-1-release-evidence-gate-before-v1-rc.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/rel-2-align-frontcomposer-cicd-with-tenants.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/rel-3-enforce-fr24-pre-publish-and-reconcile-releases.history.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/rel-3-enforce-fr24-pre-publish-and-reconcile-releases.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/rel-4-enforce-temporary-release-freeze.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/rel-5-provision-signing-identity-and-first-governed-release.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/rel-ai-1-release-evidence-ledger.md` | Same | Keep unclassified, standalone or active governance source |
| `implementation-artifacts/release-gate-repair-2026-11-16.md` | `initiative-frontcomposer/legacy-evidence/release-gate-repair-2026-11-16.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/review-prompt-actions-29703578735-blind-hunter.md` | `initiative-frontcomposer/legacy-evidence/review-prompt-actions-29703578735-blind-hunter.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/review-prompt-actions-29703578735-edge-case-hunter.md` | `initiative-frontcomposer/legacy-evidence/review-prompt-actions-29703578735-edge-case-hunter.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/review-prompt-actions-29703578735-verification-gap.md` | `initiative-frontcomposer/legacy-evidence/review-prompt-actions-29703578735-verification-gap.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/review-prompt-actions-31520364772-verification-gap-loop-2.md` | `initiative-frontcomposer/legacy-evidence/review-prompt-actions-31520364772-verification-gap-loop-2.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/review-prompt-fc-nip-contract-unblock-2026-07-05.md` | `initiative-frontcomposer/legacy-evidence/review-prompt-fc-nip-contract-unblock-2026-07-05.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/spec-10-6.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-11-11-create-contracts-ui-assembly-and-migrate-blazor-rendering-surface.md` | `initiative-frontcomposer/archive-v6/build-records/spec-11-11-create-contracts-ui-assembly-and-migrate-blazor-rendering-surface.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-11-12-relocate-runtime-and-testing-owned-types-out-of-contracts.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-relocate-runtime-and-testing-owned-types-out-of-contracts-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-13-decompose-queryrequest-through-hfc0001-migration-path.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-decompose-queryrequest-through-the-hfc0001-migration-path-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-15-storage-scope-and-snapshot-publisher-consolidation.md` | `initiative-frontcomposer/archive-v6/build-records/spec-11-15-storage-scope-and-snapshot-publisher-consolidation.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-11-17-align-shell-catalog-policy-with-builds.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-shell-bundle-split-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-2-projection-realtime-resilience.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-projection-realtime-resilience-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-22-recommended-analyzer-test-and-sample-burn-down.md` | `initiative-frontcomposer/archive-v6/build-records/spec-11-22-recommended-analyzer-test-and-sample-burn-down.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-11-23-recommended-analyzer-repository-activation.md` | `initiative-frontcomposer/archive-v6/build-records/spec-11-23-recommended-analyzer-repository-activation.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-11-24-adopt-the-owner-approved-eventstore-runtime-identity.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-adopt-the-owner-approved-eventstore-runtime-identity-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-current-eventstore-release-identity-and-evidence-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-25-eventstore-3-106-evidence-reconciliation.md` | `initiative-frontcomposer/archive-v6/build-records/spec-11-25-eventstore-3-106-evidence-reconciliation.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-11-26-analyzer-identifier-inventory-reconciliation.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-analyzer-identifier-inventory-reconciliation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-generated-command-route-acceptance-locator-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-28-fc-nip-semantic-fixture-alignment.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-fc-nip-semantic-fixture-alignment-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-29-fallback-refresh-and-view-registration-correctness.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-fallback-refresh-and-view-registration-correctness-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-3-mcp-cross-request-lifecycle-and-operability.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-mcp-cross-request-lifecycle-and-operability-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-testing-and-mcp-boundary-hardening-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-31-canonical-correlation-pseudonymization.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-canonical-correlation-pseudonymization-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-32-epic-11-artifact-integrity-enforcement.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-epic-11-artifact-integrity-enforcement-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-4-security-validation-hardening.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-security-validation-hardening-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-5-dead-css-remediation-and-visual-conformance-guards.md` | `initiative-frontcomposer/archive-v6/build-records/spec-11-5-dead-css-remediation-and-visual-conformance-guards.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-11-7-command-projection-route-contract-implementation.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-command-projection-route-contract-implementation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-11-9-shell-layering-declaration-and-route-label-relocation.md` | `initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-shell-layering-declaration-and-route-label-relocation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-12-1-i-adopter-proof-kit.md` | `initiative-frontcomposer/tickets/epic-adopters-launch-an-operations-ready-domain-shell/tickets/story-i-adopt-kit-1-publish-a-deterministic-three-call-adopter-pro-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-12-2-select-a-substitute-adopter.md` | `initiative-frontcomposer/tickets/epic-adopters-launch-an-operations-ready-domain-shell/tickets/story-a-adopt-app-1-conditional-select-a-substitute-adopter-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-i-ten-scope-1-prove-tenant-safe-operator-state-end-to-end-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-i-ux-a-make-shell-navigation-and-route-focus-deterministic-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-i-ux-b-preserve-focus-and-input-through-command-safety-outco-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-i-ux-c-announce-projection-and-command-state-without-noise-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-i-ux-d-preserve-fresh-row-meaning-across-visual-and-data-cha-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-13-6-adopt-reviewed-ci-workflow.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-adopt-reviewed-ci-workflow.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-bind-state-screenshots-to-playwright-attempts.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-bind-state-screenshots-to-playwright-attempts.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-close-automated-verification-gaps.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-close-automated-verification-gaps.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-complete-automated-accessibility-coverage.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-complete-automated-accessibility-coverage.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-correct-parties-shared-catalog-inheritance.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-correct-parties-shared-catalog-inheritance.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-fix-native-palette-option-announcements.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-fix-native-palette-option-announcements.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-make-browser-accessibility-verification-repeatable.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-make-browser-accessibility-verification-repeatable.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-make-reconciliation-outline-perceptible.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-make-reconciliation-outline-perceptible.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-qualify-full-topology-readiness.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-qualify-full-topology-readiness.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-repair-hosted-verification-blockers.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-repair-hosted-verification-blockers.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-repair-palette-absence-verification.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-repair-palette-absence-verification.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-repair-root-catalog-fallback.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-repair-root-catalog-fallback.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-rerun-browser-dotnet-gates.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-rerun-browser-dotnet-gates.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-resolve-final-accessibility-acceptance.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-resolve-final-accessibility-acceptance.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-resolve-remaining-accessibility-acceptance-blockers.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-resolve-remaining-accessibility-acceptance-blockers.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-restore-generated-field-description-layout.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-restore-generated-field-description-layout.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-stabilize-remaining-automated-verification.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-stabilize-remaining-automated-verification.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-validate-state-screenshot-pngs.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-6-validate-state-screenshot-pngs.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-i-ux-e-verify-responsive-and-assistive-accessibility-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-i-ux-f-provide-reusable-ux-assertions-for-adopters-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-13-7-reconcile-completion-evidence-and-tracking.md` | `initiative-frontcomposer/archive-v6/build-records/spec-13-7-reconcile-completion-evidence-and-tracking.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-13-8-accept-the-completed-fresh-row-live-proof.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-13-9-decide-the-exact-fluent-ui-v5-posture.md` | `initiative-frontcomposer/tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-fluent-app-1-decide-the-exact-fluent-ui-v5-posture-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-15-1-restore-current-artifact-integrity-validation.md` | `initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-plan-int-2-restore-current-artifact-integrity-validation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md` | `initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-doc-a-reconcile-component-and-page-pattern-documentation-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-15-3-align-migration-and-classification-guidance.md` | `initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-doc-b-align-migration-and-classification-guidance-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-15-4-correct-the-fluent-ui-v5-contingency-identity-2.md` | `initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-doc-c-correct-the-fluent-ui-v5-contingency-identity-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md` | `initiative-frontcomposer/archive-v6/build-records/spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-15-5-advance-the-published-baseline-to-4-7-2.md` | `initiative-frontcomposer/tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-rel-base-1-reconcile-the-published-compatibility-baseline-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-15-5-governed-policy-transition.md` | `initiative-frontcomposer/archive-v6/build-records/spec-15-5-governed-policy-transition.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md` | `initiative-frontcomposer/archive-v6/build-records/spec-15-5-prepare-the-inactive-policy-precursor.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-15-5-qualify-the-governance-transition.md` | `initiative-frontcomposer/archive-v6/build-records/spec-15-5-qualify-the-governance-transition.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md` | `initiative-frontcomposer/archive-v6/build-records/spec-15-5-reconcile-the-activation-handoff.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md` | `initiative-frontcomposer/archive-v6/build-records/spec-15-5-reconcile-the-published-compatibility-baseline.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-15-5-repair-verification-blockers.md` | `initiative-frontcomposer/archive-v6/build-records/spec-15-5-repair-verification-blockers.md` | Archive original unchanged and merge its history into the plan |
| `implementation-artifacts/spec-16-1-capture-the-current-eventstore-runtime-tuple.md` | `initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-i-evt-id-1-capture-the-current-eventstore-runtime-tuple-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-16-2-transfer-migration-approval-ownership-explicitly.md` | `initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-xfer-1-conditional-transfer-migration-approval-ownersh-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md` | `initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-17-1-reconcile-publication-governance-sources.md` | `initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md` | `initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-9-3-define-explicit-command-target-identity.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-define-explicit-command-target-identity-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-9-4-converge-terminal-outcomes-on-one-producer-boundary.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-converge-terminal-outcomes-on-one-producer-boundary-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-9-5-make-indicator-state-observable-and-scope-safe.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-make-indicator-state-observable-and-scope-safe-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-9-6-enforce-atomic-per-row-first-wins.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-enforce-atomic-per-row-first-wins-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-add-story-id-and-commit-scope-evidence-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-9-8-prove-composed-and-live-epic-9-acceptance.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/tickets/story-prove-composed-and-live-epic-9-acceptance-plan.md` | Move primary into plan and merge prior criteria and evidence |
| `implementation-artifacts/spec-actions-29110799882-enable-dependency-graph.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29112530341-repair-verify-baselines.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29182697666-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29183663764-fix-release-contracts-build.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29316660112-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29319125606-fix-release-breaking-parser.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29456680414-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29585546315-fix-cicd-2.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29585546315-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29639705961-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29643539939-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29681767891-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29703578735-fix-release-evidence-noop.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-29801109766-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-30687038981-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-30689929161-fix-ca1822.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-30793884545-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-30825852424-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-30937944081-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-30978026706-fix-source-tools-mutation.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-30999257504-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-31520364772-eliminate-stale-version-mirror-failures.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-31716385563-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-31723965027-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-31779965137-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-31783283241-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-31933295965-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-33237411829-33237411614-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-33264036185-33264035739-fix-cicd-release.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-35569823840-fix-cicd-release.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-37211983182-fix-cicd.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-actions-39123696668-fix-cicd-release.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-align-llm-commit-messages-with-commitlint-2.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-align-llm-commit-messages-with-commitlint.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-align-production-release-with-tenants.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-analyzer-governance-reliability.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-apphost-package-mode.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-approve-builds-execution-sha-to-gitlink.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-benchmark-gate-evidence.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-build-rel-1-governed-nuget-release-contract.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-eventstore-package-to-3-93-0.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-eventstore-package-to-3-98-0.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-eventstore-to-3-100-0.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-eventstore-to-3-92-0.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-eventstore-to-3-97-0.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-latest-hexalith-nuget-packages-2.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-latest-hexalith-nuget-packages.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-bump-latest-submodules-and-hexalith-packages.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-canonical-fingerprint-vector-coverage.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-centralize-package-versions-in-hexalith-builds.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-checked-task-evidence.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-ci-release-publication-2026-10-18.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-ci-scoped-catalog-qualification.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-clean-obsolete-deferred-work.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-cli-diagnostic-reporting.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-deferred-counter-and-command-forms.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-deferred-customization-overrides.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-deferred-eventstore-boundaries-and-auth-help.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-deferred-telemetry-and-generator-governance.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-deferred-tenant-boundaries.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1108.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1109.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1119.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1130.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1136.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1137-try-set-property-value-compile-time-switch-refactor.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1139.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1140.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1142.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1145.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1260-aggregate-slot-registrations.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1278-counter-slot-rerender-coverage.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1289-document-sample-analyzer-package-reference.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1290-projection-template-role-collisions.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1317-pin-tool-description-roundtrip.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1328-equate-absent-badge-mappings-on-retry.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1333-snapshot-projection-render-items.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1347-document-schema-admission-boundary.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1354-quote-literal-schema-delta-paths.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1355-preserve-delta-path-text-elements.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1361-schema-polyfill-ownership.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1372-document-stale-schema-category.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1393.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1438-unblock-retired-story-close-triggers.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1459-express-negative-readiness-fixtures.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1462-release-owner-guidance.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1470-assert-null-package-diagnostic.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1475-bound-attestation-fallback-expiry.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1483-anchor-release-evidence-matching.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1487-bound-manifest-artifact-path-checks.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1515-structure-stakeholder-signoffs.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1519.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1546-structure-fallback-approval-evidence.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1555-test-dry-run-carve-out.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1557-type-dry-run-eligibility.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1570-order-indicators-by-local-publication.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1571-dismiss-already-materialized-indicators.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1574-apphost-eventstore-aspire-pin.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1606-validate-benchmark-release-evidence.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1608-isolate-consumer-smoke-workspaces.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1649.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1670-readiness-evidence-test-counts.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1689-guard-shell-folder-namespaces.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1694.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1717-validate-guarded-import-properties.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1719-collect-dependency-graph-diagnostics.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1727-identifier-reseal-provenance.json` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1727-identifier-reseal-provenance.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1759-derive-analyzer-census-counts.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1760-reproduce-analyzer-identifier-seal.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1764-reuse-analyzer-governance-inputs.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1765-warn-before-analyzer-reviews-expire.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1775-clarify-analyzer-census-disposition-scope.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1776-annotate-historical-caller-freeze.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1777-align-sprint-release-freeze-tracking.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1778-reconcile-release-builds-pin-citations.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1779-clarify-release-publish-path-comment.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1796-ad13-policy-first-pins.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1804-restore-rel-5-review-baseline.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1812-builds-pin-placement.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1813-type-commitlint-config.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1814-execute-release-test-phase-regressions.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1817-confine-setup-skill-scaffold.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1818-stage-setup-skill-replacement.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1819-confine-legacy-cleanup-paths.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1820-preserve-legacy-help-csvs.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1820-verify-legacy-installer-ownership.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1821-merge-standalone-module-marketplaces.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1822-stage-fresh-sanctum.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1822-validate-existing-sanctum.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1823-confine-eval-fixtures.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1824-confine-eval-skill-staging.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1825-reject-duplicate-case-id-members.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1825-validate-eval-case-ids.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1827-confine-trigger-skill-staging.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1828-exact-trigger-read-path.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1828-require-complete-trigger-evidence.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1829-validate-trigger-threshold.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1830-nested-grid-command-target-identity.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1834-allocate-indicator-timers-only-for-winners.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1835-reconcile-indicator-first-wins.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1836-document-grid-indicator-first-wins.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1837-verify-indicator-suppression-in-grid.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1843-template-processor-cli-coverage.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1844-prepass-classification-coverage.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1846-protect-minor-line-patches.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1849-align-package-filenames-with-nuget.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1854-retire-story-bootstrap-authorization.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1857-authorize-non-owning-dispositions.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1859-require-major-release-for-suppressions.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1863-restore-generated-grid-header-density.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1865-prove-same-document-skip-links.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1866-verify-generated-grid-loading.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1868-bound-commit-scope-report.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1907.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1925.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1926.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1930-verify-release-eventstore-package-graph.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1932-drop-stale-package-web-endpoints.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1936.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1940.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1945.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1954.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1960.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1961.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1962.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1963.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1967.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1969.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1971.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1973.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1977.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1978.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1980.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1982.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1983.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1996-propagate-fatal-counter-subscriber-failures.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1997-remove-source-generator-boms.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1998-pin-count-only-query-payload.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-1999-unregister-page-tabs.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2000-bound-command-parse-warning-media-type.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2001-query-schema-mismatch-telemetry.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2002-observe-ulid-entropy.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2003-validate-authentication-help-anchors.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2004-report-artifact-io-failures.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2005-control-ulid-timestamp-order.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2006-palette-disposal-focus.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2007-testing-package-catalog-versions.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2008-reject-incomplete-wake-sanctum.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2009-require-autonomous-pulse-template.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2010-attestation-scan-coverage.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2011-monotonic-reconciliation-epoch.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2012-name-page-main-landmarks.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2013-docfx-runbook-negative-e2e.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2014-bound-accepted-correlation-body.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2015-publisher-ancestry-negative.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2016-document-projection-seed-scope.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2017.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2018.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2019.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2020.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2021.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2022.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2023.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2024.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2025.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2026.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2027.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2028.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2029.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2030.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2031.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2032.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-2033.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-667-followup-review-projection-realtime-resilience.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-668-followup-review-11-4-security-validation-hardening.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-671-675-harden-fc-nip-command-target-contract.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-683-command-form-emitter-test-token-anchoring.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-693-mcp-lifecycle-disposal-coverage.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-702.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-703.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-704.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-705.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-799.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-822-harden-baseline-identifiers.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-877.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-886.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-892.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-927-reuse-initial-projection-access-token.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-dw-sourcetools-generation-contracts.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-e14r-ai-1-bind-mcp-lifecycle-to-creating-principal.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-e14r-ai-2-3-non-substitutable-mcp-auth-and-api-key-scheme.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-e14r-ai-4-harden-sm-4-mcp-audit.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-enroll-approved-platform-and-mcpcli-identities-2026-10-04.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-epic-13-retrospective-follow-through.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-eventstore-builds-runtime-compatibility-successor.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-eventstore-sibling-tenants-startup.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-evidence-storage-simplification.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-finish-parties-ci-blocker.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-five-deferred-release-evidence-followups.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-five-deferred-validation-fixes.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-five-release-evidence-cli-validations.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-five-release-evidence-output-fixes.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-five-release-package-verification-fixes.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-five-render-tree-sequence-deferrals.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-five-shell-organization-deferrals.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-five-source-generator-followups.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-fix-accessibility-visual-ci-baselines.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-fix-apphost-msbuild-result-output-boundary.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-fix-apphost-startup-dependency-graph.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-fix-ci-ca1707-identifier-inventory-seal.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-fix-current-release-compatibility-gates.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-fix-release-builds-execution-sha.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-frontcomposer-ui-tenants-parties-modules-ui.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-g8-split-publisher-credential-contract.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-low-logging-governance-hardening.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-make-release-compatibility-gates-enforcing.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-mcp-schema-negotiation-regressions.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-migration-diagnostics-and-results.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-move-parties-package-versions-to-hexalith-builds.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-package-audit-provenance-bom.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-pact-provider-reconciliation-2.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-pact-provider-reconciliation.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-pr-title-squash-commit-validation.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-preserve-home-card-native-accessible-names.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-reconcile-current-eventstore-runtime-identity.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-reconcile-frozen-release-evidence-review.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-reconcile-successor-capture-target-2026-10-04.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-record-restored-release-verification-incident.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-refresh-dependencies-and-restore-release-readiness.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-refresh-hexalith-dependencies-and-fix-memories.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-refresh-toolchain-and-publish-release-2026-11-11.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-refresh-webkit-linux-engine-baselines.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-remove-author-signing-requirement.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-render-tree-generator-hardening.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-repair-builds-governance-prerequisites-blocking-11-29.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-repair-source-tools-mutation-triage-admission.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-repair-tests-ci-and-release-publication.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-requalify-selected-hosting-helper.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-run-all-tests-fix-failures-2.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-run-all-tests-fix-failures.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-set-commitlint-header-limit-to-150.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-set-commitlint-max-lines-to-200.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-settings-persistence-ci.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-skill-corpus-validation-and-discovery.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-source-generator-boundary-hardening.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-source-generator-regression-coverage.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-source-tools-fresh-mutation-controls.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-split-builds-catalog-gitlink-from-ci-cd-execution-sha.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-story-markdown-task-evidence.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-story-scope-evidence-reliability.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-strict-merge-scope-evidence.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-tenants-ui-menu-icon-label-stack.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-test-provider-lifetime-cleanup.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/spec-update-latest-submodules-and-package-versions.md` | Same | Retain standalone build input/history with no sprint identity |
| `implementation-artifacts/sprint-status.yaml` | `initiative-frontcomposer/archive-v6/sprint-status.yaml` | Archive v6 tracking or context unchanged |
| `implementation-artifacts/story-12-2-split-row-handoff.md` | `initiative-frontcomposer/tickets/epic-adopters-launch-an-operations-ready-domain-shell/legacy-evidence/story-12-2-split-row-handoff.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/story-review-reconciliation-checklist.md` | `initiative-frontcomposer/legacy-evidence/story-review-reconciliation-checklist.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/1-1-test-summary.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/legacy-evidence/tests/1-1-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/1-2-test-summary.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/legacy-evidence/tests/1-2-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/1-3-test-summary.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/legacy-evidence/tests/1-3-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/1-4-test-summary.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/legacy-evidence/tests/1-4-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/1-5-fc-doc-test-summary.md` | `initiative-frontcomposer/tickets/epic-shell-foundation-bootstrap/legacy-evidence/tests/1-5-fc-doc-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/2-1-test-summary.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/legacy-evidence/tests/2-1-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/2-2-test-summary.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/legacy-evidence/tests/2-2-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/2-3-test-summary.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/legacy-evidence/tests/2-3-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/2-6-test-summary.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/legacy-evidence/tests/2-6-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/2-7-test-summary.md` | `initiative-frontcomposer/tickets/epic-read-only-projection-experience/legacy-evidence/tests/2-7-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/4-1-test-summary.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/legacy-evidence/tests/4-1-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/4-2-test-summary.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/legacy-evidence/tests/4-2-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/4-3-test-summary.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/legacy-evidence/tests/4-3-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/4-4-test-summary.md` | `initiative-frontcomposer/tickets/epic-safe-concurrent-command-execution/legacy-evidence/tests/4-4-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/5-1-test-summary.md` | `initiative-frontcomposer/tickets/epic-ai-agent-mcp-surface/legacy-evidence/tests/5-1-test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/9-8-live-acceptance.md` | `initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/legacy-evidence/tests/9-8-live-acceptance.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/README.md` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/README.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/baseline-build.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/baseline-build.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/baseline-regressions.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/baseline-regressions.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/baseline-regressions.xml.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/baseline-regressions.xml.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/bench-prerequisite-build.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/bench-prerequisite-build.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/commitlint.json` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/commitlint.json` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/corrected-build.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/corrected-build.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/corrected-full-suite.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/corrected-full-suite.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/corrected-full-suite.xml.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/corrected-full-suite.xml.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/corrected-regressions.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/corrected-regressions.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/corrected-regressions.xml.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/corrected-regressions.xml.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/initial-full-missing-bench.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/initial-full-missing-bench.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/owner-review-build.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/owner-review-build.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/owner-review-full.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/owner-review-full.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/owner-review-full.xml.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/owner-review-full.xml.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/owner-review-initial-build-refusal.log.gz` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/owner-review-initial-build-refusal.log.gz` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/review-verification.json` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/review-verification.json` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/lifecycle-alias-and-reader-2026-11-10/verification.json` | `initiative-frontcomposer/legacy-evidence/tests/lifecycle-alias-and-reader-2026-11-10/verification.json` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/mcp-g7-security-review-2026-09-26.md` | `initiative-frontcomposer/tickets/epic-ai-integrators-expose-domain-operations-safely/legacy-evidence/tests/mcp-g7-security-review-2026-09-26.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/story-13-6-committed-reconciliation-2026-10-23.json` | `initiative-frontcomposer/legacy-evidence/tests/story-13-6-committed-reconciliation-2026-10-23.json` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/story-13-6-pass6-2026-10-23.json` | `initiative-frontcomposer/legacy-evidence/tests/story-13-6-pass6-2026-10-23.json` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/tenants-g6-product-decision-2026-09-26.md` | `initiative-frontcomposer/legacy-evidence/tests/tenants-g6-product-decision-2026-09-26.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/test-summary-1-6.md` | `initiative-frontcomposer/legacy-evidence/tests/test-summary-1-6.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/test-summary-2-4.md` | `initiative-frontcomposer/legacy-evidence/tests/test-summary-2-4.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/tests/test-summary.md` | `initiative-frontcomposer/legacy-evidence/tests/test-summary.md` | Move evidence to identified epic or initiative |
| `implementation-artifacts/visual-component-evidence-checklist.md` | Same | Keep unclassified, standalone or active governance source |
| `party-mode/memories/installed/.memlog.md` | Same | Not claimed by Method migration |
| `planning-artifacts/.memlog.md` | `initiative-frontcomposer/.memlog.md` | Move with planning folder |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/.memlog.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/.memlog.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/nonconformance-register-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/nonconformance-register-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/reconcile-delivery-split-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/reconcile-delivery-split-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/reconcile-epics-final.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/reconcile-epics-final.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/reconcile-parent-contract-split-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/reconcile-parent-contract-split-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/reconcile-parent-contract-update-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/reconcile-parent-contract-update-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/reconcile-prd-final.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/reconcile-prd-final.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/reconcile-proposal-story-final.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/reconcile-proposal-story-final.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/reconcile-story-g2-update-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/reconcile-story-g2-update-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/reconcile-validation-update-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/reconcile-validation-update-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-final.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-final.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-pass2.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-pass2.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-pass3.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-pass3.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-pass4.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-pass4.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-post-validate-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-post-validate-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-post-validate-pass2-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-post-validate-pass2-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass2-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass2-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass2-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass2-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass2-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass2-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass3-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass3-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass3-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass3-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass4-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass4-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass5-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-update-pass5-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-validate-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-validate-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-validate-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-validate-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial-validate-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial-validate-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-adversarial.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-adversarial.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-code-drift-update-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-code-drift-update-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-code-drift-update-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-code-drift-update-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-code-drift-update-pass2-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-code-drift-update-pass2-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-code-drift-validate-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-code-drift-validate-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-code-drift-validate-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-code-drift-validate-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-code-drift-validate-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-code-drift-validate-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-final.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-final.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-pass2.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-pass2.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-pass3.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-pass3.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-pass4.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-pass4.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-pass5.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-pass5.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-post-validate-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-post-validate-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-pass2-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-pass2-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-pass3-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-pass3-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-pass4-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-update-pass4-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-validate-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-validate-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-validate-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-validate-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-validate-2026-11-21.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-validate-2026-11-21.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit-validate-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit-validate-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-current-fit.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-current-fit.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-divergence-validate-2026-11-21.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-divergence-validate-2026-11-21.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-final.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-final.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-pass2.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-pass2.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-pass3.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-pass3.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-pass4.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-pass4.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-post-validate-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-post-validate-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-update-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-update-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-update-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-update-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-update-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-update-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-update-pass2-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-update-pass2-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-update-pass2-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-update-pass2-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-update-pass3-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-update-pass3-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-update-pass4-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-update-pass4-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-validate-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-validate-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-validate-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-validate-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-validate-2026-11-21.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-validate-2026-11-21.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric-validate-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric-validate-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-rubric.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-security-post-validate-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-security-post-validate-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-security-post-validate-pass2-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-security-post-validate-pass2-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-security-update-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-security-update-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-security-update-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-security-update-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-security-update-pass2-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-security-update-pass2-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-security-update-pass2-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-security-update-pass2-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-security-validate-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-security-validate-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-security-validate-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-security-validate-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-security-validate-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/reviews/review-security-validate-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/validation-report-2026-09-08.html` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-09-08.html` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/validation-report-2026-09-08.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-09-08.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/validation-report-2026-09-09.html` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-09-09.html` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/validation-report-2026-09-09.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/validation-report-2026-11-21.html` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-11-21.html` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/validation-report-2026-11-21.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-11-21.md` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/validation-report-2026-11-29.html` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-11-29.html` | Move document run whole with companions |
| `planning-artifacts/architecture/architecture-gov-1-2026-07-19/validation-report-2026-11-29.md` | `initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-11-29.md` | Move document run whole with companions |
| `planning-artifacts/architecture.md` | `initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` | Move into document run and fill missing main metadata |
| `planning-artifacts/archive/implementation-readiness-report-2026-07-05-previous-20260705-152431.md` | `initiative-frontcomposer/archive/implementation-readiness-report-2026-07-05-previous-20260705-152431.md` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/prds/prd-frontcomposer-2026-07-05/.memlog.md` | `initiative-frontcomposer/archive/prds/prd-frontcomposer-2026-07-05/.memlog.md` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/prds/prd-frontcomposer-2026-07-05/prd.md` | `initiative-frontcomposer/archive/prds/prd-frontcomposer-2026-07-05/prd.md` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/prds/prd-frontcomposer-2026-07-05/review-rubric.md` | `initiative-frontcomposer/archive/prds/prd-frontcomposer-2026-07-05/review-rubric.md` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/prds/prd-frontcomposer-2026-07-05/review-source-reconciliation.md` | `initiative-frontcomposer/archive/prds/prd-frontcomposer-2026-07-05/review-source-reconciliation.md` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/prds/prd-frontcomposer-2026-07-05/validation-report.html` | `initiative-frontcomposer/archive/prds/prd-frontcomposer-2026-07-05/validation-report.html` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/prds/prd-frontcomposer-2026-07-05/validation-report.md` | `initiative-frontcomposer/archive/prds/prd-frontcomposer-2026-07-05/validation-report.md` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/ux-designs/ux-frontcomposer-2026-07-05/.memlog.md` | `initiative-frontcomposer/archive/ux-designs/ux-frontcomposer-2026-07-05/.memlog.md` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/ux-designs/ux-frontcomposer-2026-07-05/review-rubric.md` | `initiative-frontcomposer/archive/ux-designs/ux-frontcomposer-2026-07-05/review-rubric.md` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/ux-designs/ux-frontcomposer-2026-07-05/validation-report.html` | `initiative-frontcomposer/archive/ux-designs/ux-frontcomposer-2026-07-05/validation-report.html` | Move existing historical archive byte-for-byte |
| `planning-artifacts/archive/ux-designs/ux-frontcomposer-2026-07-05/validation-report.md` | `initiative-frontcomposer/archive/ux-designs/ux-frontcomposer-2026-07-05/validation-report.md` | Move existing historical archive byte-for-byte |
| `planning-artifacts/epics.md` | `initiative-frontcomposer/archive-v6/epics.md` | Archive tracker source unchanged |
| `planning-artifacts/frontcomposer-readiness-request-2026-06-03.md` | `initiative-frontcomposer/frontcomposer-readiness-request-2026-06-03.md` | Move with planning folder |
| `planning-artifacts/g2-hexalith-builds-inline-pre-publish-gate-request.md` | `initiative-frontcomposer/g2-hexalith-builds-inline-pre-publish-gate-request.md` | Move with planning folder |
| `planning-artifacts/implementation-readiness-report-2026-06-21-1450.md` | `initiative-frontcomposer/implementation-readiness-report-2026-06-21-1450/implementation-readiness-report-2026-06-21-1450.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/implementation-readiness-report-2026-06-21.md` | `initiative-frontcomposer/implementation-readiness-report-2026-06-21/implementation-readiness-report-2026-06-21.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/implementation-readiness-report-2026-07-04.md` | `initiative-frontcomposer/implementation-readiness-report-2026-07-04/implementation-readiness-report-2026-07-04.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/implementation-readiness-report-2026-07-05-post-correct-course.md` | `initiative-frontcomposer/implementation-readiness-report-2026-07-05-post-correct-course/implementation-readiness-report-2026-07-05-post-correct-course.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/implementation-readiness-report-2026-07-05.md` | `initiative-frontcomposer/implementation-readiness-report-2026-07-05/implementation-readiness-report-2026-07-05.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/implementation-readiness-report-2026-07-15-post-correction.md` | `initiative-frontcomposer/implementation-readiness-report-2026-07-15-post-correction/implementation-readiness-report-2026-07-15-post-correction.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/implementation-readiness-report-2026-07-15.md` | `initiative-frontcomposer/implementation-readiness-report-2026-07-15/implementation-readiness-report-2026-07-15.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/implementation-readiness-report-2026-07-16-post-correction.md` | `initiative-frontcomposer/implementation-readiness-report-2026-07-16-post-correction/implementation-readiness-report-2026-07-16-post-correction.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/implementation-readiness-report-2026-07-16.md` | `initiative-frontcomposer/implementation-readiness-report-2026-07-16/implementation-readiness-report-2026-07-16.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/implementation-readiness.md` | `initiative-frontcomposer/implementation-readiness/implementation-readiness.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/prd-addendum-2026-07-05.md` | `initiative-frontcomposer/prd-addendum-2026-07-05/prd-addendum-2026-07-05.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/prd-addendum-2026-09-08.md` | `initiative-frontcomposer/prd-addendum-2026-09-08/prd-addendum-2026-09-08.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/prd.md` | `initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md` | Move into document run and fill missing main metadata |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/.memlog.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/.memlog.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/reconcile-architecture-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/reconcile-architecture-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/reconcile-prd-validation-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/reconcile-prd-validation-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/reconcile-ux-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/reconcile-ux-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/reconcile-validation-report.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/reconcile-validation-report.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-adversarial-post-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-adversarial-post-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-adversarial-post.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-adversarial-post.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-adversarial-postfix-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-adversarial-postfix-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-adversarial.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-adversarial.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-gate-postfix-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-gate-postfix-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-prose-polish-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-prose-polish-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-rubric-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-rubric-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-rubric-post-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-rubric-post-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-rubric-post.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-rubric-post.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-rubric-postfix-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-rubric-postfix-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-rubric.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-source-consistency-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-source-consistency-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-source-consistency-post-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-source-consistency-post-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-source-consistency-postfix-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-source-consistency-postfix-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-source-reconciliation-post.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-source-reconciliation-post.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-source-reconciliation.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-source-reconciliation.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/review-structure-polish-2026-09-09.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/review-structure-polish-2026-09-09.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/validation-report.html` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/validation-report.html` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-09-08/validation-report.md` | `initiative-frontcomposer/prd-frontcomposer-2026-09-08/validation-report.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/.memlog.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/.memlog.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/post-approval/.memlog.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/post-approval/.memlog.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/post-approval/review-rubric.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/post-approval/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/post-approval/review-source-consistency.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/post-approval/review-source-consistency.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/post-approval/validation-report.html` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/post-approval/validation-report.html` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/post-approval/validation-report.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/post-approval/validation-report.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/review-rubric.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/review-source-consistency.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/review-source-consistency.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/review-transport-ownership.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/review-transport-ownership.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/update/reconcile-validation.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/update/reconcile-validation.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/update/review-rubric.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/update/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/update/review-update.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/update/review-update.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/validation-report.html` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/validation-report.html` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-20/validation-report.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-20/validation-report.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/.memlog.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/.memlog.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/review-rubric.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/review-source-consistency.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/review-source-consistency.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/update/reconcile-validation.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/update/reconcile-validation.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/update/review-rubric.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/update/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/update/review-source-consistency.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/update/review-source-consistency.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/update/validation-report.html` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/update/validation-report.html` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/update/validation-report.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/update/validation-report.md` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/validation-report.html` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/validation-report.html` | Move document run whole with companions |
| `planning-artifacts/prds/prd-frontcomposer-2026-11-29/validation-report.md` | `initiative-frontcomposer/prd-frontcomposer-2026-11-29/validation-report.md` | Move document run whole with companions |
| `planning-artifacts/reconcile-prd-2026-09-09.md` | `initiative-frontcomposer/reconcile-prd-2026-09-09.md` | Move with planning folder |
| `planning-artifacts/reconcile-prd-addendum-2026-09-09.md` | `initiative-frontcomposer/reconcile-prd-addendum-2026-09-09.md` | Move with planning folder |
| `planning-artifacts/review-accessibility-oi-16-2026-09-09-pass2.md` | `initiative-frontcomposer/review-accessibility-oi-16-2026-09-09-pass2.md` | Move with planning folder |
| `planning-artifacts/review-accessibility-oi-16-2026-09-09-pass3.md` | `initiative-frontcomposer/review-accessibility-oi-16-2026-09-09-pass3.md` | Move with planning folder |
| `planning-artifacts/review-accessibility-oi-16-2026-09-09.md` | `initiative-frontcomposer/review-accessibility-oi-16-2026-09-09.md` | Move with planning folder |
| `planning-artifacts/review-accessibility.md` | `initiative-frontcomposer/review-accessibility.md` | Move with planning folder |
| `planning-artifacts/review-fluent-ui-v5-oi-16-2026-09-09-pass2.md` | `initiative-frontcomposer/review-fluent-ui-v5-oi-16-2026-09-09-pass2.md` | Move with planning folder |
| `planning-artifacts/review-fluent-ui-v5-oi-16-2026-09-09-pass3.md` | `initiative-frontcomposer/review-fluent-ui-v5-oi-16-2026-09-09-pass3.md` | Move with planning folder |
| `planning-artifacts/review-fluent-ui-v5.md` | `initiative-frontcomposer/review-fluent-ui-v5.md` | Move with planning folder |
| `planning-artifacts/review-prose-oi-16-2026-09-09.md` | `initiative-frontcomposer/review-prose-oi-16-2026-09-09.md` | Move with planning folder |
| `planning-artifacts/review-rubric-oi-16-2026-09-09-pass2.md` | `initiative-frontcomposer/review-rubric-oi-16-2026-09-09-pass2.md` | Move with planning folder |
| `planning-artifacts/review-rubric-oi-16-2026-09-09-pass3.md` | `initiative-frontcomposer/review-rubric-oi-16-2026-09-09-pass3.md` | Move with planning folder |
| `planning-artifacts/review-rubric-oi-16-2026-09-09.md` | `initiative-frontcomposer/review-rubric-oi-16-2026-09-09.md` | Move with planning folder |
| `planning-artifacts/review-rubric.md` | `initiative-frontcomposer/review-rubric.md` | Move with planning folder |
| `planning-artifacts/review-structure-oi-16-2026-09-09.md` | `initiative-frontcomposer/review-structure-oi-16-2026-09-09.md` | Move with planning folder |
| `planning-artifacts/sprint-change-proposal-2026-06-07.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-07/sprint-change-proposal-2026-06-07.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-08.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-08/sprint-change-proposal-2026-06-08.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-09-fluent-v5-domain-ui.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-09-fluent-v5-domain-ui/sprint-change-proposal-2026-06-09-fluent-v5-domain-ui.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-09-shell-account-hamburger.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-09-shell-account-hamburger/sprint-change-proposal-2026-06-09-shell-account-hamburger.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-09.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-09/sprint-change-proposal-2026-06-09.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-14-shell-security-helper.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-14-shell-security-helper/sprint-change-proposal-2026-06-14-shell-security-helper.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-16-tenants-grid-fluent.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-16-tenants-grid-fluent/sprint-change-proposal-2026-06-16-tenants-grid-fluent.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-17-fluent-accordion-page-sections.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-17-fluent-accordion-page-sections/sprint-change-proposal-2026-06-17-fluent-accordion-page-sections.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-17-fluent-ui-project-policy.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-17-fluent-ui-project-policy/sprint-change-proposal-2026-06-17-fluent-ui-project-policy.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-19-deferred-work-fluent-backlog-burndown.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-19-deferred-work-fluent-backlog-burndown/sprint-change-proposal-2026-06-19-deferred-work-fluent-backlog-burndown.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-19-deferred-work-followups.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-19-deferred-work-followups/sprint-change-proposal-2026-06-19-deferred-work-followups.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-19-fluent-layout-components.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-19-fluent-layout-components/sprint-change-proposal-2026-06-19-fluent-layout-components.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-19-fluent-theme-redefinition.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-19-fluent-theme-redefinition/sprint-change-proposal-2026-06-19-fluent-theme-redefinition.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-19-nav-single-active-item.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-19-nav-single-active-item/sprint-change-proposal-2026-06-19-nav-single-active-item.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-20-ai-response-progress-transport.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-20-ai-response-progress-transport/sprint-change-proposal-2026-06-20-ai-response-progress-transport.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-21-readiness-residuals.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-21-readiness-residuals/sprint-change-proposal-2026-06-21-readiness-residuals.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-21.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-21/sprint-change-proposal-2026-06-21.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-24-shell-header-actions-right.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-24-shell-header-actions-right/sprint-change-proposal-2026-06-24-shell-header-actions-right.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-25-aspire-grade-visual-refresh.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-25-aspire-grade-visual-refresh/sprint-change-proposal-2026-06-25-aspire-grade-visual-refresh.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-26-submodules-references.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-26-submodules-references/sprint-change-proposal-2026-06-26-submodules-references.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-26.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-26/sprint-change-proposal-2026-06-26.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-06-29.md` | `initiative-frontcomposer/sprint-change-proposal-2026-06-29/sprint-change-proposal-2026-06-29.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-01-epic-1-retro-follow-through.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-01-epic-1-retro-follow-through/sprint-change-proposal-2026-07-01-epic-1-retro-follow-through.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-01-epic-3-retro-followthrough.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-01-epic-3-retro-followthrough/sprint-change-proposal-2026-07-01-epic-3-retro-followthrough.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-01-epic-5-retro-follow-through.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-01-epic-5-retro-follow-through/sprint-change-proposal-2026-07-01-epic-5-retro-follow-through.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-01-epic-6-retro-follow-through.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-01-epic-6-retro-follow-through/sprint-change-proposal-2026-07-01-epic-6-retro-follow-through.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-01-epic-7-retro-follow-through.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-01-epic-7-retro-follow-through/sprint-change-proposal-2026-07-01-epic-7-retro-follow-through.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-01-epic-8-retro-follow-through.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-01-epic-8-retro-follow-through/sprint-change-proposal-2026-07-01-epic-8-retro-follow-through.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-01-tenants-ui-menu-icon-label-stack.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-01-tenants-ui-menu-icon-label-stack/sprint-change-proposal-2026-07-01-tenants-ui-menu-icon-label-stack.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-01.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-01/sprint-change-proposal-2026-07-01.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-04.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-04/sprint-change-proposal-2026-07-04.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-actions-28735104670-28735104665.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-actions-28735104670-28735104665/sprint-change-proposal-2026-07-05-actions-28735104670-28735104665.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-actions-28740837670-nu5104-release-pack.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-actions-28740837670-nu5104-release-pack/sprint-change-proposal-2026-07-05-actions-28740837670-nu5104-release-pack.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-actions-28741272096-attestation-governance.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-actions-28741272096-attestation-governance/sprint-change-proposal-2026-07-05-actions-28741272096-attestation-governance.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-authoring-sentinel-guard.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-authoring-sentinel-guard/sprint-change-proposal-2026-07-05-authoring-sentinel-guard.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-ci-package-boundary-fluent-pin.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-ci-package-boundary-fluent-pin/sprint-change-proposal-2026-07-05-ci-package-boundary-fluent-pin.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-ci-release-gate-fix.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-ci-release-gate-fix/sprint-change-proposal-2026-07-05-ci-release-gate-fix.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-e10r-ai-1-artifact-validation-hard-blocker.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-e10r-ai-1-artifact-validation-hard-blocker/sprint-change-proposal-2026-07-05-e10r-ai-1-artifact-validation-hard-blocker.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-e10r-ai-2-contract-doc-verification.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-e10r-ai-2-contract-doc-verification/sprint-change-proposal-2026-07-05-e10r-ai-2-contract-doc-verification.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-e10r-ai-3-testing-privacy-into-11-6.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-e10r-ai-3-testing-privacy-into-11-6/sprint-change-proposal-2026-07-05-e10r-ai-3-testing-privacy-into-11-6.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-e11-contracts-kernel-split.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-e11-contracts-kernel-split/sprint-change-proposal-2026-07-05-e11-contracts-kernel-split.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-e11-route-contract-decision.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-e11-route-contract-decision/sprint-change-proposal-2026-07-05-e11-route-contract-decision.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-e8-ai-2-doc-metadata.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-e8-ai-2-doc-metadata/sprint-change-proposal-2026-07-05-e8-ai-2-doc-metadata.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-e8-ai-4-accent-governance-record.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-e8-ai-4-accent-governance-record/sprint-change-proposal-2026-07-05-e8-ai-4-accent-governance-record.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-e8-ai-5-browser-visual-ci-evidence.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-e8-ai-5-browser-visual-ci-evidence/sprint-change-proposal-2026-07-05-e8-ai-5-browser-visual-ci-evidence.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-epic-1-residual-wording-decisions.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-epic-1-residual-wording-decisions/sprint-change-proposal-2026-07-05-epic-1-residual-wording-decisions.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-post-readiness-follow-up.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-post-readiness-follow-up/sprint-change-proposal-2026-07-05-post-readiness-follow-up.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-prd-ai-1.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-prd-ai-1/sprint-change-proposal-2026-07-05-prd-ai-1.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-readiness-major-issues.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-readiness-major-issues/sprint-change-proposal-2026-07-05-readiness-major-issues.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-rel-ai-1-release-evidence-gate.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-rel-ai-1-release-evidence-gate/sprint-change-proposal-2026-07-05-rel-ai-1-release-evidence-gate.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-story-2-6-fresh-row-independence.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-story-2-6-fresh-row-independence/sprint-change-proposal-2026-07-05-story-2-6-fresh-row-independence.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05-test-evidence-language-standard.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05-test-evidence-language-standard/sprint-change-proposal-2026-07-05-test-evidence-language-standard.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-05.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-05/sprint-change-proposal-2026-07-05.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-06-node-playwright-docs.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-06-node-playwright-docs/sprint-change-proposal-2026-07-06-node-playwright-docs.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-08-github-actions-ci-release-fix.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-08-github-actions-ci-release-fix/sprint-change-proposal-2026-07-08-github-actions-ci-release-fix.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-09-tenants-cicd-alignment.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-09-tenants-cicd-alignment/sprint-change-proposal-2026-07-09-tenants-cicd-alignment.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-13-rel-ai-1-fr24-rehome-into-rel-2.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-13-rel-ai-1-fr24-rehome-into-rel-2/sprint-change-proposal-2026-07-13-rel-ai-1-fr24-rehome-into-rel-2.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-15-governed-release-upstream-contract.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-15-governed-release-upstream-contract/sprint-change-proposal-2026-07-15-governed-release-upstream-contract.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-15-rel-ai-1-prepublish-enforcement.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-15-rel-ai-1-prepublish-enforcement/sprint-change-proposal-2026-07-15-rel-ai-1-prepublish-enforcement.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-15-release-freeze-enforcement.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-15-release-freeze-enforcement/sprint-change-proposal-2026-07-15-release-freeze-enforcement.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-15.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-15/sprint-change-proposal-2026-07-15.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-16-implementation-readiness-reconciliation.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-16-implementation-readiness-reconciliation/sprint-change-proposal-2026-07-16-implementation-readiness-reconciliation.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-16.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-16/sprint-change-proposal-2026-07-16.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-17-eventstore-runtime-adoption.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-17-eventstore-runtime-adoption/sprint-change-proposal-2026-07-17-eventstore-runtime-adoption.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-07-19.md` | `initiative-frontcomposer/sprint-change-proposal-2026-07-19/sprint-change-proposal-2026-07-19.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-08-02.md` | `initiative-frontcomposer/sprint-change-proposal-2026-08-02/sprint-change-proposal-2026-08-02.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-08-03.md` | `initiative-frontcomposer/sprint-change-proposal-2026-08-03/sprint-change-proposal-2026-08-03.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-08-12.md` | `initiative-frontcomposer/sprint-change-proposal-2026-08-12/sprint-change-proposal-2026-08-12.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-09-11.md` | `initiative-frontcomposer/sprint-change-proposal-2026-09-11/sprint-change-proposal-2026-09-11.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-09-22.md` | `initiative-frontcomposer/sprint-change-proposal-2026-09-22/sprint-change-proposal-2026-09-22.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-10-21.md` | `initiative-frontcomposer/sprint-change-proposal-2026-10-21/sprint-change-proposal-2026-10-21.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md` | `initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze.md` | `initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-11-16.md` | `initiative-frontcomposer/sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-11-20.md` | `initiative-frontcomposer/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-11-21.md` | `initiative-frontcomposer/sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-11-22.md` | `initiative-frontcomposer/sprint-change-proposal-2026-11-22/sprint-change-proposal-2026-11-22.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-11-29-epic-17-handoff-and-approval.md` | `initiative-frontcomposer/sprint-change-proposal-2026-11-29-epic-17-handoff-and-approval/sprint-change-proposal-2026-11-29-epic-17-handoff-and-approval.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-11-29-readiness-reconciliation.md` | `initiative-frontcomposer/sprint-change-proposal-2026-11-29-readiness-reconciliation/sprint-change-proposal-2026-11-29-readiness-reconciliation.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/sprint-change-proposal-2026-11-29.md` | `initiative-frontcomposer/sprint-change-proposal-2026-11-29/sprint-change-proposal-2026-11-29.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/ux-design-detailed-2026-07-05.md` | `initiative-frontcomposer/ux-frontcomposer-2026-07-05/ux-design-detailed-2026-07-05.md` | Move into document run and fill missing main metadata |
| `planning-artifacts/ux-design.md` | `initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md` | Move into document run and fill missing main metadata |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/.memlog.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/.memlog.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/DESIGN.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/EXPERIENCE.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/reconcile-architecture.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/reconcile-architecture.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/reconcile-epics.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/reconcile-epics.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/reconcile-legacy-ux.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/reconcile-legacy-ux.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/reconcile-product.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/reconcile-product.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-2026-11-21/review-rubric.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-2026-11-21/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-2026-11-21/validation-report.html` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-2026-11-21/validation-report.html` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-2026-11-21/validation-report.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-2026-11-21/validation-report.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-accessibility.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-accessibility.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/review-accessibility.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/review-accessibility.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/review-fluent-ui-v5.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/review-fluent-ui-v5.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/review-rubric.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/validation-report.html` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/validation-report.html` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/validation-report.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-after-update-2026-11-21/validation-report.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-fluent-ui-v5.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-fluent-ui-v5.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-rubric.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/review-security-tenancy.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/review-security-tenancy.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/validation-2026-11-21/review-accessibility.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/validation-2026-11-21/review-accessibility.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/validation-2026-11-21/review-fluent-ui-v5.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/validation-2026-11-21/review-fluent-ui-v5.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/validation-2026-11-21/review-rubric.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/validation-2026-11-21/review-rubric.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/validation-2026-11-21/validation-report.html` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/validation-2026-11-21/validation-report.html` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/validation-2026-11-21/validation-report.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/validation-2026-11-21/validation-report.md` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/validation-report.html` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/validation-report.html` | Move document run whole with companions |
| `planning-artifacts/ux-designs/ux-frontcomposer-2026-09-09/validation-report.md` | `initiative-frontcomposer/ux-frontcomposer-2026-09-09/validation-report.md` | Move document run whole with companions |
| `planning-artifacts/ux-experience-2026-07-05.md` | `initiative-frontcomposer/ux-frontcomposer-2026-07-05/ux-experience-2026-07-05.md` | Move into document run and fill missing main metadata |
| `planning-artifacts/validation-report-oi-16-2026-09-09.html` | `initiative-frontcomposer/validation-report-oi-16-2026-09-09/validation-report-oi-16-2026-09-09.html` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/validation-report-oi-16-2026-09-09.md` | `initiative-frontcomposer/validation-report-oi-16-2026-09-09/validation-report-oi-16-2026-09-09.md` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/validation-report.html` | `initiative-frontcomposer/validation-report/validation-report.html` | Move into its own run and keep matching HTML/XML companions |
| `planning-artifacts/validation-report.md` | `initiative-frontcomposer/validation-report/validation-report.md` | Move into its own run and keep matching HTML/XML companions |
| `project-context.md` | Same | Not claimed by Method migration |
| `project-docs/api-contracts.md` | Same | Not claimed by Method migration |
| `project-docs/architecture-quality-review-2026-07-04.md` | Same | Not claimed by Method migration |
| `project-docs/architecture.md` | Same | Not claimed by Method migration |
| `project-docs/component-inventory.md` | Same | Not claimed by Method migration |
| `project-docs/contribution-guide.md` | Same | Not claimed by Method migration |
| `project-docs/data-models.md` | Same | Not claimed by Method migration |
| `project-docs/deployment-guide.md` | Same | Not claimed by Method migration |
| `project-docs/development-guide.md` | Same | Not claimed by Method migration |
| `project-docs/index.md` | Same | Not claimed by Method migration |
| `project-docs/project-overview.md` | Same | Not claimed by Method migration |
| `project-docs/project-scan-report.json` | Same | Not claimed by Method migration |
| `project-docs/source-tree-analysis.md` | Same | Not claimed by Method migration |
| `specs/spec-gov-1/.memlog.md` | `initiative-frontcomposer/spec-gov-1/.memlog.md` | Move linked standalone GOV-1 spec with memlog and decisions |
| `specs/spec-gov-1/SPEC.md` | `initiative-frontcomposer/spec-gov-1/spec-gov-1.md` | Move linked standalone GOV-1 spec with memlog and decisions |
| `specs/spec-gov-1/owner-decisions.md` | `initiative-frontcomposer/spec-gov-1/owner-decisions.md` | Move linked standalone GOV-1 spec with memlog and decisions |
| `spike-notes/1-0-shell-integration-spike-2026-06-03.md` | Same | Not claimed by Method migration |

## Appendix C — Outside-store references to triage

Candidates from tracked files outside the store and installation, plus the active local Loop override. Some paths are historical or generic fixtures and must not be blindly replaced.

| File | Lines |
| --- | --- |
| `.agent/skills/bmad-build/step-01-clarify-and-route.md` | 47 |
| `.agent/skills/bmad-build/step-03-implement.md` | 27 |
| `.agent/skills/bmad-build/step-05-present.md` | 17 |
| `.agent/skills/bmad-build/step-oneshot.md` | 17, 81 |
| `.agent/skills/bmad-build/sync-sprint-status.md` | 1 |
| `.agent/skills/bmad-code-review/SKILL.md` | 49 |
| `.agent/skills/bmad-code-review/steps/step-04-present.md` | 96 |
| `.agent/skills/bmad-correct-course/checklist.md` | 256 |
| `.agent/skills/bmad-loop-resolve/SKILL.md` | 36, 278 |
| `.agent/skills/bmad-loop-setup/SKILL.md` | 124 |
| `.agent/skills/bmad-loop-setup/assets/module.yaml` | 16 |
| `.agent/skills/bmad-retrospective/SKILL.md` | 22, 41, 46, 50, 52, 55 |
| `.agent/skills/bmad-retrospective/references/acceptance-verdict.md` | 23, 29, 47 |
| `.agent/skills/bmad-retrospective/references/evidence-gathering.md` | 12 |
| `.agent/skills/bmad-retrospective/references/retro-document.md` | 3, 23, 40, 44, 66 |
| `.agent/skills/bmad-retrospective/scripts/sprint_status.py` | 5, 664, 678, 697 |
| `.agent/skills/bmad-retrospective/scripts/tests/test_sprint_status.py` | 133, 139, 179, 206, 224, 258, 281, 303, 321, 340, 466, 500, 518, 606, 641, 674, 703, 728, 747, 765, 811, 839, 861, 869, 879, 885, 887, 905, 915, 941, 1191, 1417, 1439, 1464, 1481 |
| `.agent/skills/bmad-spec/SKILL.md` | 158 |
| `.agent/skills/bmad-sprint-planning/SKILL.md` | 8, 18, 21, 46, 61 |
| `.agent/skills/bmad-sprint-planning/customize.toml` | 36 |
| `.agent/skills/bmad-sprint-planning/references/fix-sprint-status.md` | 3, 11, 22 |
| `.agent/skills/bmad-sprint-planning/references/generate-tracking.md` | 11 |
| `.agent/skills/bmad-sprint-planning/references/status-view.md` | 7, 14 |
| `.agent/skills/bmad-sprint-planning/references/validate.md` | 3, 7 |
| `.agent/skills/bmad-sprint-planning/scripts/sprint_plan.py` | 5, 52, 550 |
| `.agent/skills/bmad-sprint-planning/scripts/tests/test_sprint_plan.py` | 48, 272, 315, 370, 487 |
| `.agent/skills/bmad-testarch-atdd/atdd-checklist-template.md` | 331 |
| `.agent/skills/bmad-testarch-atdd/resources/atdd-checklist-2-4-guest-checkout.example.md` | 510 |
| `.agent/skills/bmad-testarch-test-design/steps-c/step-01-detect-mode.md` | 65 |
| `.agent/skills/bmad-workflow-builder/assets/sample-customize-product-brief.toml` | 27 |
| `.agents/skills/bmad-correct-course/checklist.md` | 256 |
| `.agents/skills/bmad-loop-resolve/SKILL.md` | 36, 310 |
| `.agents/skills/bmad-loop-setup/SKILL.md` | 124 |
| `.agents/skills/bmad-loop-setup/assets/module.yaml` | 17 |
| `.agents/skills/bmad-spec/SKILL.md` | 158 |
| `.agents/skills/bmad-sprint-planning/SKILL.md` | 8, 18, 21, 46, 61 |
| `.agents/skills/bmad-sprint-planning/customize.toml` | 36 |
| `.agents/skills/bmad-sprint-planning/references/fix-sprint-status.md` | 3, 11, 22 |
| `.agents/skills/bmad-sprint-planning/references/generate-tracking.md` | 11 |
| `.agents/skills/bmad-sprint-planning/references/status-view.md` | 7, 14 |
| `.agents/skills/bmad-sprint-planning/references/validate.md` | 3, 7 |
| `.agents/skills/bmad-sprint-planning/scripts/sprint_plan.py` | 5, 52, 550 |
| `.agents/skills/bmad-sprint-planning/scripts/tests/test_sprint_plan.py` | 48, 272, 315, 370, 487 |
| `.agents/skills/bmad-tea-automate/red/atdd-checklist-template.md` | 338 |
| `.agents/skills/bmad-tea-automate/red/resources/atdd-checklist-2-4-guest-checkout.example.md` | 515 |
| `.agents/skills/bmad-tea-test-design/steps-c/step-01-detect-mode.md` | 70 |
| `.agents/skills/bmad-testarch-atdd/atdd-checklist-template.md` | 331 |
| `.agents/skills/bmad-testarch-atdd/resources/atdd-checklist-2-4-guest-checkout.example.md` | 510 |
| `.agents/skills/bmad-testarch-test-design/steps-c/step-01-detect-mode.md` | 65 |
| `.agents/skills/bmad-workflow-builder/assets/sample-customize-product-brief.toml` | 27 |
| `.agents/skills/bmod-bmad-loop/help/help.md` | 14 |
| `.agents/skills/bmod-method/help/routing.toml` | 112 |
| `.agents/skills/bmod-method/help/v6-to-v7.md` | 18 |
| `.agents/skills/bmod-method/migration-1.toml` | 8, 12, 55, 127, 133, 137, 151 |
| `.bmad-loop/policy.toml` | 41, 46 |
| `.claude/skills/bmad-correct-course/checklist.md` | 256 |
| `.claude/skills/bmad-spec/SKILL.md` | 158 |
| `.claude/skills/bmad-sprint-planning/SKILL.md` | 8, 18, 21, 46, 61 |
| `.claude/skills/bmad-sprint-planning/customize.toml` | 36 |
| `.claude/skills/bmad-sprint-planning/references/fix-sprint-status.md` | 3, 11, 22 |
| `.claude/skills/bmad-sprint-planning/references/generate-tracking.md` | 11 |
| `.claude/skills/bmad-sprint-planning/references/status-view.md` | 7, 14 |
| `.claude/skills/bmad-sprint-planning/references/validate.md` | 3, 7 |
| `.claude/skills/bmad-sprint-planning/scripts/sprint_plan.py` | 5, 52, 550 |
| `.claude/skills/bmad-sprint-planning/scripts/tests/test_sprint_plan.py` | 48, 272, 315, 370, 487 |
| `.claude/skills/bmad-testarch-atdd/atdd-checklist-template.md` | 331 |
| `.claude/skills/bmad-testarch-atdd/resources/atdd-checklist-2-4-guest-checkout.example.md` | 510 |
| `.claude/skills/bmad-testarch-test-design/steps-c/step-01-detect-mode.md` | 65 |
| `.claude/skills/bmad-workflow-builder/assets/sample-customize-product-brief.toml` | 27 |
| `.github/CODEOWNERS` | 10 |
| `.github/copilot-instructions.md` | 86, 100 |
| `AGENTS.md` | 86, 100 |
| `CLAUDE.md` | 86, 100 |
| `README.md` | 30, 31 |
| `docs/accessibility-verification/baseline-change-rationale.md` | 23, 32, 45 |
| `docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md` | 85 |
| `docs/accessibility-verification/story-13-6-manual-walkthrough.md` | 9, 36 |
| `docs/diagnostics/README.md` | 19 |
| `docs/fluent-ui-v5-contingency.md` | 36 |
| `docs/hot-reload-guide.md` | 55, 93, 177 |
| `docs/how-to/adopter-bootstrap-proof.md` | 15 |
| `docs/reference/pact-contracts.md` | 89 |
| `docs/reference/story-artifact-validation.md` | 104, 105, 173, 366, 389 |
| `docs/release-incident-response.md` | 19, 258, 281, 427 |
| `docs/release-trusted-publishing.md` | 24, 36 |
| `eng/check-committed-files.sh` | 23 |
| `eng/tests/test_validate_story_artifacts.py` | 38, 213, 225, 232, 250, 275, 286, 298, 355, 405, 450, 479, 511, 561, 683, 715, 726, 743, 758, 762, 779, 797, 837, 875, 890, 910, 921, 945, 956, 972, 1093, 1123, 1157, 1200, 1218, 1234, 1241, 1253, 1269, 1284, 1302, 1321, 1339, 1354, 1410, 1428, 1445, 1463, 1474, 1491, 1506, 1524, 1542, 1558, 1562, 1577, 1592, 1602, 1618, 3352, 3403, 3643, 3672, 3673, 3675, 3676, 3697, 3713, 3745, 3834, 3944, 3984, 4046, 4092, 4287, 4294, 4313, 4320, 4489, 4504, 5255, 5420, 5431, 5482, 5656, 5657, 5696, 5698, 5702, 5743, 5767, 5790, 5812, 5846, 5870, 5897, 5950, 5975, 5998, 6003, 6005, 6008, 6013, 6027, 6034, 6041, 6050, 6078, 6087, 6095, 6110, 6123, 6164, 6174, 6184, 6195, 6245, 6252, 6255, 6256, 6257, 6271, 6280, 6328, 6471, 6478, 6479, 6485, 6487, 6488, 6495, 6498, 6551, 6562, 6580, 6604 |
| `eng/validate-story-artifacts.py` | 317, 329, 330, 331, 332, 347, 358, 415, 416, 515, 522, 537, 545, 556, 1208, 1239, 1266, 1276, 1286, 1398, 1420, 1428, 1429, 1431, 1442, 1443, 1445, 1451, 1463 |
| `jobs/preflight-code-review.py` | 36, 37, 39, 78, 80 |
| `jobs/story-code-review.md` | 11, 33, 35, 36, 83, 84, 104, 105, 106, 152, 183, 257, 276, 286, 295, 321 |
| `jobs/story-predev-hardening-task.md` | 30, 32, 40, 56, 57, 58, 86, 127, 136, 170, 193, 306, 312 |
| `tests/Hexalith.FrontComposer.Shell.Tests/Architecture/AuthBoundaryTests.cs` | 59 |
| `tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerIdentifierInventoryDeltaTests.cs` | 85 |
| `tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerPolicyGovernanceTests.cs` | 2354 |
| `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs` | 1045 |
| `tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/DiagnosticRegistryTests.cs` | 1996 |
| `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs` | 519 |
| `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/FcNipCommandTargetIdentityContractTests.cs` | 14 |
| `tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-regression-evidence.json` | 6, 77, 186, 295, 404, 513, 622, 731, 840, 949, 1058, 1167, 1276, 1385, 1494, 1603, 1723, 1843, 1963, 2072, 2181, 2290, 2399, 2508, 2617, 2726, 2835, 2944, 3053, 3162, 3271, 3380, 3489, 3598, 3707, 3816, 3925, 4034, 4143, 4308, 4415, 4524, 4633, 4800, 4965, 5130, 5295, 5460, 5625, 5790, 5955, 6057, 6166, 6275, 6384, 6493, 6602, 6711, 6820, 6929, 7038, 7147, 7256, 7365, 7474, 7583, 7769, 7878, 7980, 8082, 8195, 8297, 8432, 8567, 8691, 8793, 8895, 8997, 9099, 9201, 9303, 9405, 9507, 9609, 9711, 9813, 9915, 10017, 10119, 10221, 10323, 10425, 10527, 10629, 10731, 10833 |
| `tests/README.md` | 343, 352 |
| `tests/contract-fixtures/fc-nip-command-target-identity-contract.json` | 152, 168, 179 |
| `tests/e2e/fixtures/lifecycle.fixture.ts` | 5 |
| `tests/e2e/specs/fc-nip-command-target-identity-contract.spec.ts` | 10 |
| `tests/eng/test_check_committed_files.py` | 19, 86, 165 |

## Approved ledger and compatibility amendment

The user approved this migration and the validator and BMad Loop compatibility work. During that work, the installed Loop 0.13.2 was found to support the native `tickets` queue. That queue resolves the ledger beside the active initiative. The user separately approved compact archiving and moving the live ledger there, superseding the original stay disposition for `implementation-artifacts/deferred-work.md` alone in Appendix B. Its two existing archive files stay at their previous paths.

- Move the live ledger to `initiative-frontcomposer/deferred-work.md`. Native archiving alone left it above the file limit. Keep all recognized IDs, statuses, open bodies and load-bearing closed-stub fields, compact archived headings, and keep original archived bodies reachable by ID.
- Retain `initiative-frontcomposer/deferred-work-archive.md` as the native sibling archive, incorporating the original unsuffixed archive and 91 newly archived closed bodies. Keep the existing September archive unchanged. Retain the 30 unnumbered prose blocks in `initiative-frontcomposer/deferred-work-source-notes.md`, with predecessor IDs and original order. Unnumbered notes are not classified as closed.
- The ledger-only rehearsal measured 814,247, 875,344 and 382,082 bytes respectively. It preserved all 1,365 IDs and statuses, all 352 open bodies, and the next ID `DW-2034`. Existing `DEF-9-4-` diagnostic reconciliation text remained in the live ledger. No file-size allowance was widened.
- Switch the local ignored `.bmad-loop/policy.toml` to `[stories] source = "tickets"` only after verified activation. Preserve the existing review, adapter, sweep and gate options. Use read-only validation and the no-spawn queue preview, not dispatch.

During rehearsal, Story 11.25's evidence-reconciliation file was found explicitly superseded. The crosswalk uses the active done record `spec-11-25-current-eventstore-release-identity-and-evidence.md` as primary and preserves `spec-11-25-eventstore-3-106-evidence-reconciliation.md` in the archive and prior-build history. Identity, status, and planned location did not change.

The same explicit supersession correction applies to 11.5, 11.11, 11.15, 11.22 and 11.23. The successor remains primary, and the superseded record and its original provenance remain in prior builds.


## Completed cutover and verification

Compatibility checkpoint `0443a274ee95790cba93113542a11a2e9c7d358f`. Atomic cutover `5c1740532b112b5a5f3e281cf9fb9ae7073711c7`.
Both commits passed repository-pinned commitlint 21.2.4 (0 problems, 0 warnings).
Nothing was pushed.

| Check | Result |
| --- | --- |
| Source accounting | Passed. 915 files reconciled against the backup. 547 moved, 368 stayed. The 368 unmoved files and 57 archived originals were byte-identical to their source copies. |
| Document layout and historical editions | Passed. Main documents or routers are present for all moved runs, dated names retained, historical archive bytes unchanged, and the empty store-root archive and backlog have `.gitkeep`. |
| Ticket totals, identity and lifecycle | Passed. Native `tickets.py status` resolves 17 epics and 142 entries with no reported problems. All 142 `find` calls matched status and leaf/plan disposition. There are 126 plans, six minimal plans for missing numbered records, and no fabricated epic leaf files. 124 done, 16 backlog, 16.3 in progress and 17.2 in review. |
| Evidence and history | Passed. Retrospectives are beside their owning epics. Explicitly superseded records remain in prior builds or the archive. Full prior bodies for 13.6 are retained as unchanged linked archive files so its live plan stays below the repository cap. Git follows archived `epics.md` past the cutover. Rewritten plans also carry their exact v6 source identity when present. |
| Requirements | Passed. Native `tickets.py trace` reported clean coverage with no unmapped or dangling requirements. |
| Embedded spec migration | Not applicable. No pre-release embedded spec was present in the source. GOV-1 moved as a standalone document run, not as a ticket fold. |
| Live links and fragments | 1180 distinct rewrites applied, no reported new fragment failures. The auditor found 37 pre-existing or external unresolved paths, listed below. No frozen block was changed to obtain a link pass. |
| Active initiative and module paths | Passed. A pathless `tickets.py status` resolves `initiative-frontcomposer`. The output store and TEA config paths were unchanged. |
| Git, backup and size | Passed. Same owning repository, no reference submodule or workflow changed. The backup remains ignored and unchanged. `bash eng/check-committed-files.sh` passed (7,475 tracked objects checked at cutover); diffs passed whitespace checks. |
| Story validator | Passed on the live v7 tree. The validator suite completed 256 tests with 2 history-dependent skips. Immutable Story 11.32 replay, the malformed-v7 negatives, and the approved v6 archive proof passed. |
| BMad Loop | `bmad-loop validate --project . --json` passed in native tickets mode (30 OK, 3 warnings, 0 problems). The warnings concern ignored installer-owned v6 keys, previously tracked render files, and the pre-existing missing Claude StopFailure hook. `bmad-loop run --project . --dry-run --max-stories 1` read the native queue and spawned no work. |
| Ledger | The one live ledger moved with all 1,365 IDs and statuses; all 352 open bodies verified unchanged. 91 closed records were newly archived and 30 unnumbered note blocks preserved. All three live/companion files passed the size guard. The final compacted ledger passed the targeted .NET registry reconciliation test. |
| Path consumers | Static DocFX source validation passed (`-SkipDocFx -SkipSnippetBuild`). Disposable path verification passed four FC-NIP browserless Playwright checks and 12 focused .NET checks. The final ledger test was rerun on the cutover commit and passed. No full solution or hosted CI run was performed. |

The approved release incident runbook was kept byte-exact at SHA-256
`056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340`.
Its original GitHub `main` references were retained to preserve the approved
artifact bytes. Historical or exact approval-bound references were not turned into
new approvals. Legacy manual v6 review jobs still expect their old inputs and were
not reimplemented. Appendix C lists external paths at the source baseline, including
historical references. Live affected consumers were adjusted separately from
historical inputs.

### Missing source baselines

No trustworthy primary baseline was recorded for these 16 stories. No current
revision was guessed for them.

`1.1`, `3.2`, `3.5`, `6.2`, `7.1`, `11.0`, `11.8`, `11.22`, `11.23`, `11.26`, `11.27`, `14.1`, `14.2`, `14.3`, `15.6`, `15.7`.

### Pre-existing or external unresolved link inventory

| Original source | Target |
| --- | --- |
| `_bmad-output/implementation-artifacts/11-14-update-architecture-context-ux-and-package-compat-docs.md` | `../../eng/pack_release_packages.py#L29` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-09-30-test-hardening/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-01-review-15/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-01-review-16/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-01-review-resume/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-01-review-verification/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-04-review-21/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-04-review-22/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-04-review-24/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-04-review-25/implementation-verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-04-review-25/matrix-audit.json` |
| `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md` | `evidence/frontcomposer-story-13-3/2026-10-04-review-25/review-triage.json` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/input-reuse.json` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/visual-diagnosis.md` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/b5-component-comparison.json` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/c2-focused-implementation.json` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/report.md` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/review5-focused-implementation.json` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-16-gap-closure/review-current-2026-10-17/zero-field-wrap-proof.json` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-17-review-continuation/review-2026-10-17-verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-17-review-continuation/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md` | `evidence/story-13-6/2026-10-18-build-resume/verification.json` |
| `_bmad-output/implementation-artifacts/spec-13-8-accept-the-completed-fresh-row-live-proof.md` | `evidence/story-13-8/9-8-live-proof-7a573763.tar.gz` |
| `_bmad-output/implementation-artifacts/spec-13-8-accept-the-completed-fresh-row-live-proof.md` | `evidence/story-13-8/validate-epic9-artifacts.mjs` |
| `_bmad-output/implementation-artifacts/spec-13-9-decide-the-exact-fluent-ui-v5-posture.md` | `evidence/story-13-6/2026-10-18-repeatable-browser-reviewed/candidate.json` |
| `_bmad-output/implementation-artifacts/spec-15-3-align-migration-and-classification-guidance.md` | `./9.1-to-9.2.md` |
| `_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md` | `../release-incident-response.html` |
| `_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md` | `release-incident-response.html` |
| `_bmad-output/implementation-artifacts/tests/mcp-g7-security-review-2026-09-26.md` | `mcp-g7-build-test-2026-09-26.txt` |
| `_bmad-output/implementation-artifacts/tests/mcp-g7-security-review-2026-09-26.md` | `mcp-g7-build-test-v2-2026-09-26.txt` |
| `_bmad-output/implementation-artifacts/tests/mcp-g7-security-review-2026-09-26.md` | `mcp-g7-candidate-2026-09-26.json` |
| `_bmad-output/implementation-artifacts/tests/mcp-g7-security-review-2026-09-26.md` | `mcp-g7-candidate-v2-2026-09-26.json` |
| `_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-code-drift-validate-2026-11-29.md` | `../../../implementation-artifacts/spec-17-1-reconcile-publication-governance-sources.md#source-digests-for-the-2026-11-19-trusted-publishing-amendment` |
| `_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/reviews/review-code-drift-validate-2026-11-29.md` | `../../../implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md#final-revised-runbook-approval-and-completion-receipt--2026-11-17` |
| `_bmad-output/planning-artifacts/prd-addendum-2026-09-08.md` | `../../references/Hexalith.AI.Tools/hexalith-mcpcli-migration-instructions.md#named-local-tooling-exemptions-120-amendment` |
| `_bmad-output/planning-artifacts/prd.md` | `../../references/Hexalith.AI.Tools/hexalith-mcpcli-migration-instructions.md#named-local-tooling-exemptions-120-amendment` |

The ignored backup is the owner’s to retain or delete once satisfied. Sofia (`bmad-agent-po`) is the v7 entry point for initiative, epic and story planning. Use `bmad-build` with the next eligible ticket ref, no pulled story file required. Existing standalone intent remains valid build input.

## GOV-1 follow-up on 2027-01-02

The December migration is complete. This follow-up covers the one standalone specification in the current v7 initiative. The original move table above records where files went in December.

### Scope and recovery

The user requested the remaining migration. Keep the existing repository, store, initiative, configuration, ticket IDs, statuses and baselines. No story conversion, workspace change or publication is involved. Before editing, a byte comparison verified all 289 files in `_bmad/` and 1,162 in `_bmad-output/` against the ignored backup `.v6-v7-migration-backup-20270102-0929/` at revision `4a4af02b8`. Keep that backup out of Git.

### Approved changes

1. Merge `initiative-frontcomposer/spec-gov-1/spec-gov-1.md` into `initiative-frontcomposer/initiative-frontcomposer.md`. Map capabilities 1–6 in order to R39–R44, preserving intent, success criteria, the authority of the original contract, constraints, exclusions and owner questions.
2. Append the specification history to the initiative's `.memlog.md` in order. Move `owner-decisions.md` beside the initiative and remove the superseded folder only after preserving all three files' content.
3. Replace live references in the initiative, GOV-1 architecture and reviews, PRD validation documents, release epic and two story plans. Preserve historical source identities and the December move table. Remove the generated self-reference. Resolve the four obsolete companion paths using the December mappings for the GOV-1 architecture, project architecture, G2 gate request and PRD.
4. Check for broken links, unresolved capability references and external readers. Compare all 157 initiative tickets and the single backlog ticket against the backup. Record the results here and commit the migration locally.

A repository search found no code, tests, scripts, CI or external documentation reading the old paths. Archives, party-mode history, other module output and unrelated documents remain in place. The dry run detected one specification, six capabilities and no folder conflicts. The user approved the merge, removal of the superseded folder, link repairs and local commits on 2027-01-02.

### Verification on 2027-01-02

| Check | Result |
| --- | --- |
| Specification | Passed. Compared all six intents and success criteria, 13 constraints, four non-goals and five open questions with the backup. The original source IDs remain on R39–R44. The purpose, success signal and both logs appear in order in the initiative history. The owner register differs only in relative links. |
| Paths | Passed. Verified 28 local links including 11 anchors, seven metadata references and seven historical citations against Git. The four obsolete planning paths now resolve. The PRD HTML report links to the moved register. November reviews cite the corresponding committed source lines. Historical paths in the December inventory and logs remain unchanged. |
| External readers | Passed. A second search found no consumers outside the store. No new broken references or unmapped capability IDs remain. |
| Ticket state | Passed. The ticket status command returned the same 157 initiative tickets (129 done, 12 in review, 11 planned, three in backlog and two in progress) and one separate backlog ticket in review. Only the initiative's companions, unadopted documents and open question count changed. The count rose from three to eight. All existing story plans match the backup apart from the two plans with updated owner links. No new baseline gaps arose. |
| Remaining migrations | Passed. The second specification scan reported zero folds and zero problems. The initiative and epic breakdowns already use the current ticket layout. |
| Scope and recovery | Passed. All 1,451 backup files remain outside Git. Configuration and archives stayed in place. The December checks for workspace moves, story conversion, epic reconciliation, plan generation and archival do not apply to this follow-up. |
