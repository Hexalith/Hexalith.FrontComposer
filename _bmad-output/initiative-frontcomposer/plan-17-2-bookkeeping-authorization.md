---
title: "Recognize one published non-owning bookkeeping commit"
type: chore
created: "2026-12-06"
status: built
baseline_revision: "dda213460f69b4e3b7e707918ec99979bf50e96b"
route: full
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: ["quick"]
review_loop_iteration: 0
context: ["AGENTS.md", "docs/reference/story-artifact-validation.md"]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

The December 6 strict rerun in the live plan failed only on a published bookkeeping commit with a story-matching subject. The [December 5 receipt](plan-17-2-strict-history-maintenance.md#resolution-receipt--2026-12-05) already accounts for all ten File List entries. Success is a strict HEAD pass with all 14 bookkeeping paths visible and zero ownership.

## Boundaries & Constraints

**Always:** Authorize this one commit in code. Keep maintenance separate from story bookkeeping and omit the bare story ID from any maintenance commit subject.

**Never:** Rewrite history, grant ownership, or relax ordinary strict rules. Leave the live plan (including File List and baselines), archives, runbook, status, Story 17.8, GOV-I, G-8, and publication authorization untouched.

## I/O & Edge-Case Matrix

| Scenario | Expected behavior |
| --- | --- |
| Exact row passes all pins | Report `historical-bookkeeping` and `story_id_matches: true`. Strict JSON shows the live plan as `listed-unowned` and 13 paths as `unowned`. No aliases or reconciliation credit. |
| Candidate predates the row | The original 17 pins remain required. Migration replay still passes. |
| Exact row fails a pin | Refuse authorization and identify the failed pin. Exclusions cannot change the result. |
| Different commit with the same subject and the same mixed paths | Keep ordinary `interleaved` and exit 1. |

</frozen-after-approval>

## Code Map

- `eng/validate-story-artifacts.py` — extend `story_17_2_history_failures` and `collect_commit_scope_evidence`. Reuse `collect_commit_paths` with replacement objects disabled. Leave reporting, both classification allowlists, and reconciliation unchanged.
- `eng/tests/test_validate_story_artifacts.py` — extend `Story172HistoryRecoveryTests`, retaining its pinned migration test and independent raw Git diff helper.
- `docs/reference/story-artifact-validation.md` — update the classification table and v7 history section. Keep the bounded text preview unchanged and JSON exhaustive.

## Design Notes

Require the exact canonical v7 plan path below, story ID `17.2`, and full `66250f89230e1b261b51ce873c83d96176a9d325` in both declared baselines and the resolved baseline. Only if `90bd0f62c12412184299abade0dd91f18d8301fb` is in the collected range, add its checks to the existing atomic recovery gate. Require sole parent `85eaea969d1abeef4defc7a5a5646d0bb935a92a`, subject `fix: story 17.2`, exact unfiltered File List intersection of the canonical plan alone, and exact count and set equality against these 14 raw paths:

- `_bmad-output/initiative-frontcomposer/plan-17-2-strict-history-maintenance.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md`
- `docs/reference/story-artifact-validation.md`
- `eng/tests/test_validate_story_artifacts.py`
- `eng/validate-story-artifacts.py`
- `references/Hexalith.AI.Tools`
- `references/Hexalith.CiCd`
- `references/Hexalith.Commons`
- `references/Hexalith.EventStore`
- `references/Hexalith.Memories`
- `references/Hexalith.Parties`
- `references/Hexalith.Platform`
- `references/Hexalith.PolymorphicSerializations`
- `references/Hexalith.Tenants`

Keep the literal inventory separate from the required overlap table. Classify before `interleaved`. No new CLI or prose override. Any ignored declaration stays visible.

## Tasks & Acceptance

- [x] `eng/validate-story-artifacts.py` — implement the optional pin and non-owning classification.
- [x] `eng/tests/test_validate_story_artifacts.py` — compare the published row's 14 JSON paths to an independent parent diff. Isolate that row and assert no changed files or declared non-owning credit. Verify eight owners, ten reconciled entries, nine prior overlaps, and 1,163 migration paths.
- [x] `eng/tests/test_validate_story_artifacts.py` — vary story path/ID, baselines, parent/merge shape, subject, inventory (missing, substituted, duplicate), and intersection (including under exclusion). Reject prose authorization. A synthetic sibling with the same parent, tree and subject but a different SHA, and a later mixed commit atop the accepted commit, must each remain `interleaved` and exit 1. Retain workspace and `unmapped` regressions.
- [x] `docs/reference/story-artifact-validation.md` — document the code-only pin and report labels.

## Implementation Notes

The live story receipt was already modified at approval and was left byte-for-byte unchanged. No story edits or staging were part of the implementation.

The updated validator passed in a clean detached replay of `dda213460f69b4e3b7e707918ec99979bf50e96b`. The report has eight `historical-owned` rows covering the original ten File List entries, nine `historical-overlap` rows including all 1,163 migration paths, and one `historical-bookkeeping` row with all 14 paths and no ownership. The pre-integration live checkout correctly failed on this untracked standalone plan alone.

The full validator unit suite ran 266 tests with 264 passes and two optional story-automator skips. The exact lookalike and a later mixed commit both failed as `interleaved`. The repository artifact check, scoped docs check, and diff whitespace check passed. The post-integration HEAD report and Sofia handoff belong in [local verification artifacts](../../artifacts/verification/story-17-2/bookkeeping-authorization/), outside story bookkeeping.

## Plan Change Log

## Review Triage Log

Quick review: two low findings patched, one false as a maintenance defect.

| Verdict | Finding | Disposition and evidence |
| --- | --- | --- |
| Low | A copied plan did not name the failed canonical-path pin. | Patched. The diagnostic applies only to the exact SHA under the wrong path with the same story ID. The row remains `interleaved` and gains no historical grant. |
| Low | The general subject rule did not mention historical precedence. | Patched. The reference now qualifies the rule without letting story declarations suppress interleaving. |
| False | The workspace review snapshot contains the live plan's December 6 receipt. | This was present before implementation. The live plan's byte hash is unchanged and the receipt is not a maintenance file. |

## Verification

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest eng.tests.test_validate_story_artifacts` and `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py --project-root .` must pass. Run `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` in a `run-with-temp` disposable checkout and run `git diff --check`.
- Once integrated at HEAD, rerun verbatim in the actual checkout. Do not hide dirty paths. Any authorized maintenance commit contains only the validator, tests, reference, and standalone plan and passes commitlint.

```bash
run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py \
  --story _bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md \
  --candidate HEAD --json
```

- Give Sofia the candidate SHA, exit 0, JSON location, row/path counts, and negative results. Sofia owns closure.
