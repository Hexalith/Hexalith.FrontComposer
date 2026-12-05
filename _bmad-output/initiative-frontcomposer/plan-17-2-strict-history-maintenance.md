---
title: "Repair Story 17.2 strict history attribution"
type: "chore"
created: "2026-12-05"
status: "built"
baseline_revision: "43580b58d8c553fded6b60f8c55d6bb101714db3"
route: "full"
route_source: "auto"
risk: "medium"
review: "quick"
review_source: "pinned"
lenses_ran: ["quick"]
context: ["AGENTS.md", "docs/reference/story-artifact-validation.md"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

The Product Owner cannot close Story 17.2 because strict validation misattributes pre-migration paths and untitled delivery commits. The approved maintenance repairs ownership using immutable Git evidence without reopening the story or relaxing normal strict rules.

## Boundaries & Constraints

**Always:** Bind recovery to the canonical v7 plan, Story 17.2, its original baseline, the migration, and exact reviewed commits and path sets. Every original Git path remains visible. The v7 File List reconciles only paths actually delivered by the story.

**Never:** Rewrite history, stage, commit, push, change the baseline or archive, transfer ownership from another change, change the ordinary validation rules, mark Story 17.2 done, or change Story 17.8, GOV-I, G-8, or publication authorization.

</frozen-after-approval>

## Code Map

- `eng/validate-story-artifacts.py` — `collect_commit_scope_evidence`, `collect_reconciled_changed_files`, and `labelled_commit_paths` are the strict collection, reconciliation, and report boundaries. Follow the established code-only, fail-closed Story 13.7 precedent without widening its scope or the mutable declaration grammar.
- `eng/tests/test_validate_story_artifacts.py` — use pinned-history and synthetic negative regressions.
- `docs/reference/story-artifact-validation.md` — document the narrow recovery and report labels.
- [Story plan](tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#v7-board-reconciliation--2026-12-05) — contains the preserved failure record and exact command. Add a resolution receipt, keep the approved content and status, and document exact maintenance workspace paths separately from delivered scope.

## Tasks & Acceptance

- [x] Pin ownership to eight delivery/review commits. Five subject-matching commits `b23b4cb9`, `eae2cccf`, `36b17753`, `ad278791`, `0b7925e8` and three nonmatching commits `9d1e4f49`, `7ff569d8`, `fc0bdb93`. Canonicalize all SHA constants from Git. Use the complete raw path inventories (including the old spec, tracker, epic context and ledger where touched). Map old paths to the exact corresponding v7 File List entries only on these eight rows. Keep original spellings in evidence and indicate reconciliation destinations. The spec maps to the v7 plan, tracker and context to unchanged archives, and the ledger to its live listed successor (its migration also produced archive and source-notes records).
- [x] Authorize exact non-owning overlaps only for migration `5c174053` and `be9b965a`, `ed60b984`, `793b9566`, `d5ee9fae`, `7cd673a1`, `8758f064`, `8d70061f`, `210277a6`. Preserve all raw paths, and make no reconciliation contribution from these rows. Authorize only their exact approved current File List intersections. Do not blanket-alias legacy paths or bless their 364 additional overlaps.
- [x] Fail closed on missing approved history, identity/baseline mismatch, raw path or parent drift, or widened/missing authorized File List intersection. Verify unfiltered paths for authorization and preserve exclusion behavior for actual reconciliation. Future matching/interleaved and nonmatching/unmapped commits, workspace cases, and other stories retain all prior enforcement. Story prose cannot create or change this authority.
- [x] Prove the exact strict case and negative guards with tests. Record results for Product Owner closure in the separate plan and a short receipt in the story plan, preserving the original v7 board decision and archived records.

## Verification

- Rerun the recorded strict HEAD command with the actual working tree. Require exit 0, eight exact historically owned rows, nine exact non-owning rows, and no new ownership on migration or later commits.
- Run the repository-wide validator, targeted and existing legacy authorization tests, and `git diff --check`. Inspect the final diff and confirm archive, baseline, runbook, ticket status and adjacent gates are untouched.

## Resolution receipt — 2026-12-05

The [recorded strict invocation](tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#v7-board-reconciliation--2026-12-05)
passed at `43580b58d8c553fded6b60f8c55d6bb101714db3` against the actual working tree.
The JSON has eight `historical-owned` rows and nine `historical-overlap` rows.
The eight owned rows reconcile exactly the ten existing File List entries,
and all 1,163 original Git paths remain visible on the migration row. Neither the
migration nor later commits contribute ownership.

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py --project-root .` passed.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest eng.tests.test_validate_story_artifacts` completed after the review patches with 263 tests run, 261 passed, 2 skipped, and no failures. The Story 17.2 and existing Story 9.7 and 13.7 authorization tests use published Git fixtures. The Story 17.2 fixture replays from the migration without requiring the local review HEAD.
- The docs content check passed using `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` in a disposable checkout.
- `git diff --check` passed. Local logs and full strict JSON are in `artifacts/verification/story-17-2/strict-history-maintenance/`.

The maintenance paths below are documented separately from Story 17.2's File List.

- `eng/validate-story-artifacts.py`
- `eng/tests/test_validate_story_artifacts.py`
- `docs/reference/story-artifact-validation.md`
- `_bmad-output/initiative-frontcomposer/plan-17-2-strict-history-maintenance.md`

Keep those four paths separate from any later Story 17.2 plan receipt or board
bookkeeping. A future commit that mixes the live story plan and maintenance paths
must still fail ordinary strict classification. If applied later, the
maintenance-only commit must not carry a bare Story 17.2 ID in its subject.
Keep the story-only receipt separate for the Product Owner. This handoff does
not stage or commit either change.

The live plan keeps the original v7 board decision and `in-review` status.
Only the now-resolved validator blocker is cleared. The baseline, File List,
approved runbook, archived records, Story 17.8, GOV-I, G-8, and publication
authorization are unchanged. The Product Owner can rerun strict validation
and make the closure decision independently.

## Review Triage Log

| Finding | Disposition | Result |
| --- | --- | --- |
| The v7 parser collapsed two baseline declarations before the history check. | Patched | Both parsed declarations must equal the full pinned SHA. CLI tests show that either missing or shortened declaration withholds all grants even with an exact `--base`. |
| An exclusion on a legacy spelling produced a generic error, and a destination exclusion could advise removing the pinned entry. | Patched | Both spellings now identify the historical source and advise narrowing the exclusion. Tests verify the diagnostic and unchanged non-ownership. |
| Outside-CI fixture availability checked only the migration tip. | Patched | It now checks baseline ancestry, so a checkout without the pinned range cannot be mistaken for a runnable historical fixture. |
| The review snapshot showed ten pre-existing submodule differences. | Outside maintenance scope | None was authored, staged, or included in the maintenance-only patch. The story records them only as pre-existing workspace state. |
| The initial receipt omitted outcomes for the focused and legacy authorization tests. | Patched | The verification receipt records the final commands and results. |
