---
title: Review the integrated accessibility corrections
type: chore
ticket: 32
created: '2026-12-20'
status: blocked
baseline_revision: '355ebc88ee24190901f5caa564d031f258c1abda'
route: oneshot
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-responsive-navigation.html"]
blocked_at: "2027-01-02"
blocked_reason: "0d8a7a6fd with Builds v6.28.0 passed F13 activation replay and push CI 53299252235 attempt 1 (Firefox and WebKit each had 1 retry). Await fresh integrated verification, fresh written F8 coverage for both lockfiles (EndToEnd changed in beaa21079), exact-head hosted PR, and independent hosted F7 review covering R3, visual/helper changes, and F34/F35/F39/17.27. Hold 17.33 for separate authorization."
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2, R3, R4, R5

Story 17.32 requires an independent decision on whether QA can begin 17.33. The pushed review covers an older source and Builds pair. Earlier automated passes missed three High findings.

Compare the replacement against 17.24, including preserved 17.19–23 behavior and the six correction stories. Challenge each High with a negative control and trace each finding to evidence, impact and owner. Repeat the regression and accessibility checks. Match review, audit disposition and green hosted CI to both full revisions. Withhold handoff on any blocker and return defects to their owners. Keep native delivery and Product acceptance separate.

</frozen-after-approval>

## Implementation Notes

**[Hosted CI 52080233100, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52080233100/job/161034986592) failed.** Shell and QA own the Stage 3 timeout (6,797.71 s). All 9,480 local Release tests passed on rerun. Framework and QA must examine the [WebKit focus retry](story-review-the-integrated-accessibility-corrections-result.md#browser-and-accessibility-results-on-the-replacement) in 17.29. Require green CI on the verified pair before F7 can clear the hold. The independent reviewer must disposition F34, F35, F39 and the 17.27 timing comparison. Keep 17.33 in the backlog pending separate authorization.

**27 December 2026.** [F25 publication and live QA](story-verify-projection-recovery-and-diagnostic-help-result.md#27-december-2026-published-help) resolved the publication hold. Use the [replacement receipt](story-review-the-integrated-accessibility-corrections-result.md#27-december-2026-replacement-verification) for the current gates. Keep 17.33 held. Earlier entries below preserve their original inputs and results.

The new review can use a short companion to [the previous record](../../../review-oi-16-story-17-32.md). The product, fixtures and tests are unchanged since that review. Keep its original findings and evidence intact. Run verification in isolated copies and record fresh results separately.

Added the [candidate review](../../../review-oi-16-story-17-32-recheck.md). The hosted run references the correct Builds pin. The critical audit and dependency graph checks still fail. New disposable controls exercise the generated provider and remove specimen assistance on reset.

The candidate remains fixed at the baseline revision above (`355ebc88ee24190901f5caa564d031f258c1abda` + Builds `27a6f6b1123fdc961388b149a0145ffa406a9f97`, `v6.22.4`). After hosted CI #2046 finished at 17:18 UTC, three local review-documentation commits (`d429177780343e47e29566fa0b87d7385f9bae7f`, `47fe2f8036444455aaec3cc563ba2dddcb3fef63`, and `93af541e35e21b57c4ecdc4eeede3a08a4466874`) recorded these two documents on `main`, advancing `main` ahead of the tested candidate without changing product inputs (leaving F7 provenance open). This review reports only on the tested pair. Any proposed replacement needs its own review and matching CI.

The serial Release run passed 9,418 tests after a partial parallel run. All three hosted browser jobs failed. The report retains the owner register and the unverified native checks. Completion of this plan records a hold on 17.33.

## Review Triage Log

- **Medium, patched (R2, R3).** Both rejection replays passed the initial focus and paint checks before failing at `responsive-accessibility.ts:1152`. Corrected the report to distinguish pre-removal focus from unverified recovery.
- **Medium, patched (R2, R4).** The Chromium validator excluded ten of 111 files. Matched all 15 missing state names to the separate replay and recorded 101 eligible initial states.
- **Medium, patched (R2, R5).** The Chromium failures at `responsive-accessibility.spec.ts:1203,1240` concern ArrowRight and a local popup. Assigned both to Framework and QA in 17.31 independently of the live 404.
- **Medium, patched (R2, R5).** Firefox observed a second scroll callback at `projection-command-announcements.spec.ts:462`. Assigned a controlled timing check to Framework and QA in 17.31 because dispatch can precede disposal after 33 ms.

## Verification

- Verified both Git revisions (`355ebc88ee24190901f5caa564d031f258c1abda` and Builds `27a6f6b1123fdc961388b149a0145ffa406a9f97` / `v6.22.4`), the seven 17.24 bundle checksums, hosted CI #2046 attempt 1 (`50647861249`, failed on all three browser jobs), and missing hosted review provenance (F7). Local `python3 references/Hexalith.Builds/check.py` was not re-run on `v6.22.4` and is recorded as an explicit omission.
- Ran focused Release classes (1,939/0/0 across 114 classes), Release solution default lane (`--max-parallel-test-modules 2`: 9,310/10/0 with 98 CLI tests unexecuted; `--max-parallel-test-modules 1`: 9,418/0/0), `npm ci`/`npm audit --json` (exit 1, critical `cross-spawn` 7.0.6, F8), `npm run typecheck`, `dependency_graph.py validate` (exit 1, F13), browser journeys, per-engine accessibility suites + artifact validation (only WebKit passed locally), and isolated `--last-failed` replays with unchanged limits.
- Reconciled AE-01–09, AM-01–32, failing controls, omissions, owners, delta findings (`F44`–`F47`), and release gates against the [story](story-review-the-integrated-accessibility-corrections.md); verified source anchors and `git diff --check`.

## Code Review

### 2026-12-20

**Code review complete.** 0 `decision-needed` (1 resolved to `patch`), 9 `patch`, 0 `defer`, 3 rejected.

- [x] [Review][Patch] F1 · Four new recheck follow-ups are unregistered and the story review section still points only to the superseded review [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-32-recheck.md:14,61,66,68]
- [x] [Review][Patch] F2 · Builds guard (`python3 references/Hexalith.Builds/check.py`) omission not recorded on the updated Builds pin (Option 1: record explicit local omission while noting hosted CI #2046 `Build and tests` passed on `v6.22.4`, keeping `SHA256SUMS` intact) [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-32-recheck.md:10-20]
- [x] [Review][Patch] F3 · Hosted artifact provenance digests/URLs are omitted and artifact-validation failures are only partially reported [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-32-recheck.md:10,26-32]
- [x] [Review][Patch] F4 · Initial Chromium AE-05 focus-geometry failure is omitted and accessibility metrics are not reconciled across replays [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-32-recheck.md:64,70-77]
- [x] [Review][Patch] F5 · Exact verification commands are omitted and reproduction instructions contradict the hardcoded script path [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-32-recheck.md:80-87]
- [x] [Review][Patch] F6 · Evidentiary upgrades from new recheck controls are not reconciled with the delegated finding register [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-32-recheck.md:14,46-50]
- [x] [Review][Patch] F7 · Two source line anchors in the recheck report target blank lines [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-32-recheck.md:24,68]
- [x] [Review][Patch] F8 · Local verification table conventions are inconsistent and obscure 98 unexecuted CLI tests [_bmad-output/initiative-frontcomposer/review-oi-16-story-17-32-recheck.md:55-60]
- [x] [Review][Patch] F9 · Story plan omits the third post-candidate commit, misstates commit timing, and leaves verification as an imperative checklist [_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-review-the-integrated-accessibility-corrections-plan.md:35,47-51]

#### Rejected

- R13 · Hold verdict instead of QA handoff (`false`). Story 17.32 R4 and R5 require withholding QA handoff and returning blocking findings to their owning stories when CI fails, provenance is missing, or blockers remain, and the frozen plan intent scopes this change to recording that hold decision (`status: built` marks the plan ready for code review, not accepted for 17.33 handoff).
- R17 · Unchanged scope elements carried forward without re-evidencing (`false`). `git log --stat 94f823d52..355ebc88e` confirms zero product, localization, generated-path, specimen, or test files changed between candidates (only CI/Builds in `d13ba002` and review docs in `355ebc88e`), and the recheck re-executed the Release solution (9,418 tests), focused suites, and browser suites on `355ebc88e` without claiming acceptance from the prior report.
- R20 · Local `OpenAI Codex` markdown attribution instead of hosted independent review (`false`). The recheck explicitly records missing hosted independent review provenance as blocking finding F7 (`review-oi-16-story-17-32-recheck.md:18`) and withholds QA handoff accordingly.
