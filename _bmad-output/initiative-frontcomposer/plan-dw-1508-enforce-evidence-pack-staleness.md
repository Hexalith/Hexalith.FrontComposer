---
title: 'Enforce accessibility evidence pack staleness checks (DW-1508)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '9ec641bfcc6ac82cf1024f74f40a78d1db60fae5'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The `release_candidate.freshness_rule` field in accessibility evidence packs was purely descriptive prose; no automated check detected candidate commit drift, branch/tag drift, stale or predating stakeholder sign-offs, or signed approval references pointing at superseded commits.

**Approach:** Extend `eng/validate-accessibility-evidence-pack.mjs` with fail-closed staleness enforcement options (`--expected-commit`, `--check-head`, `--expected-branch-or-tag`, `--expected-commit-date`, `--max-age-days`, `--now`), internal commit-reference consistency checks on signed stakeholder approvals, and strict CLI option parsing while keeping default invocation backwards-compatible for the historical `blocked` unbound pack. Document the commands and semantics in `docs/accessibility-verification/README.md` and cover positive, boundary, and negative cases in `tests/eng/validate-accessibility-evidence-pack.test.mjs`.

</frozen-after-approval>

## Implementation Notes

- Default invocation (`node eng/validate-accessibility-evidence-pack.mjs` with or without a file path) remains backwards-compatible for the committed `blocked` pack with `release_candidate.commit: "unbound"` and adds an unconditional check rejecting any `signed` stakeholder entry whose `scope` or `evidence_ref` embeds a 40-character hexadecimal commit SHA contradicting `release_candidate.commit` (without false positives on 64-character SHA-256 digests).
- `--expected-commit <40-hex-sha>` normalizes uppercase/mixed-case hex case-insensitively, rejects non-40-hex or all-zero SHAs fail-closed, and rejects any drifted or `unbound` pack regardless of classification (reporting how many signed stakeholder sign-offs must be revalidated or reset to `pending`).
- `--check-head` resolves current Git `HEAD` commit SHA and committer ISO-8601 timestamp via `git log -1 --format=%H%n%cI HEAD` (mutually exclusive with `--expected-commit` and `--expected-commit-date`), fails closed when Git or `HEAD` is unavailable, and enforces both commit identity and that no `signed` sign-off predates `HEAD` beyond the UTC-12 timezone floor.
- `--expected-branch-or-tag`, `--expected-commit-date`, and `--max-age-days` (with deterministic timezone-qualified `--now`) enforce branch/tag identity, commit-date floors, and sign-off age ceilings fail-closed.
- Self-review caught and tightened three edge cases: strict newline trimming (no leading-whitespace stripping) when parsing `git log` output, rejecting empty positional path arguments (`""`) as CLI usage error (exit 2) rather than falling through to `readFileSync`, and rejecting non-plain option objects (such as `Date` or arrays) in `normalizeValidationOptions`.
- Scoped strictly to DW-1508; DW-1507 (trusted-domain / link-rot rules) and DW-1503 (per-artifact `sanitization_status`) were left untouched.

## Verification

- `node --test tests/eng/validate-accessibility-evidence-pack.test.mjs`: 22 passed, 0 failed, 0 skipped.
- `node eng/validate-accessibility-evidence-pack.mjs` and `node eng/validate-accessibility-evidence-pack.mjs docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md`: exited 0.
- `pwsh -NoLogo -NoProfile -File ./eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`: passed.
- `DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --no-artifact-post-processing --filter-class '*DocsSiteValidationTests'`: 109 passed, 0 failed, 0 skipped.
- `DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-artifact-post-processing --filter-class '*CiGovernanceTests'`: 122 passed, 0 failed, 0 skipped.
- Hygiene checks (`git diff --check`, UTF-8 BOM check, `bash eng/check-committed-files.sh`, and `npx --no -- commitlint --edit`) passed.
