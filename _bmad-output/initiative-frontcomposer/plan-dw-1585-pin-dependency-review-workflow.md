---
title: 'Pin dependency-review reusable workflow to immutable Builds commit (DW-1585)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '90f0e4a326db706885cbfa0fd71007c2f6e0fdb7'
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

**Problem:** `.github/workflows/dependency-review.yml` references `Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@main`, allowing the reviewed PR dependency-review gate implementation to drift silently between runs.

**Approach:** Confirm `.github/workflows/dependency-review.yml` is outside AD-13 `evaluator_authorizations` and `consumer_source_projections`, pin it to the immutable 40-character lowercase hexadecimal `Hexalith.Builds` commit `e4c75d97deb0a22ea277dcffe4712f65ba62aad0` (matching the sealed `references/Hexalith.Builds` revision, blob `a48412e2f16858dc2fecde19ff1a201b5f5a03cf`), add a focused regression test in `tests/eng/test_release_contract.py` enforcing immutable pinning and target-blob verification, and verify with `actionlint`, the `tests/eng/` suites, dependency-graph validation, and the prebuilt `.NET` governance suites.

</frozen-after-approval>

## Implementation Notes

- Verified `.github/workflows/dependency-review.yml` is not listed in `eng/dependency-graph-policy.json` (`evaluator_authorizations` covers `ci.yml`, `release.yml`, and `release-evidence.yml` only; `consumer_source_projections` covers the Platform AppHost projection only) and is not gated by AD-13 two-phase pin activation.
- Verified `.github/workflows/dependency-review.yml` inside `references/Hexalith.Builds` is byte-identical (blob `a48412e2f16858dc2fecde19ff1a201b5f5a03cf`) across the approved Release Builds execution SHA (`360a2b9c4e96809365a7de785be9a68152d5ac28`), the CI Builds execution SHA (`7d2019adf4591a2c320a9288f76fc5f0f6905f65`), and the sealed `references/Hexalith.Builds` submodule HEAD (`e4c75d97deb0a22ea277dcffe4712f65ba62aad0`), and all three commits are reachable on `origin/main`.
- Selected `e4c75d97deb0a22ea277dcffe4712f65ba62aad0` because it matches the sealed `references/Hexalith.Builds` gitlink in `eng/dependency-graph-policy.json` and is always present in `--depth 1` CI submodule checkouts (`initialize-build`).
- Updated `.github/workflows/dependency-review.yml` to pin `uses: Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@e4c75d97deb0a22ea277dcffe4712f65ba62aad0` with an explanatory comment documenting the pinned commit, blob SHA, and prohibition on mutable `@main` refs.
- Added `DependencyReviewWorkflowPinTests` and `_extract_dependency_review_pinned_sha` to `tests/eng/test_release_contract.py` (which runs in blocking Gate 2b of `.github/workflows/quality.yml`), asserting:
  - `.github/workflows/dependency-review.yml` declares exactly one `uses:` entry matching `Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@<40-lowercase-hex-sha>` (non-zero) and no additional/flow-style `Hexalith.Builds` references.
  - When `references/Hexalith.Builds` is initialized and holds the pinned commit (always true locally and in `--depth 1` CI for the current submodule revision), `<sha>:.github/workflows/dependency-review.yml` resolves to a regular `100644` blob containing `workflow_call:`.
  - Negative controls reject `@main`, tags (`@v6.15.2`), short SHAs, uppercase SHAs, all-zero SHAs, `${{ ... }}` expressions, wrong workflow paths, missing `uses:`, duplicate `uses:`, and flow-style `{ uses: ...@main }` lines while allowing comments.

## Review Triage Log

- Self-review tightened `_extract_dependency_review_pinned_sha` to scan every non-comment line for `Hexalith/Hexalith.Builds/...` references (`builds_refs != uses_values`) so flow-style mappings like `{ uses: Hexalith/Hexalith.Builds/... @main }` cannot bypass the line-start `uses:` matcher, added a dedicated negative-control subtest (`flow-style-mutable-ref`), and verified CRLF line endings match `.gitattributes` / `.editorconfig`.

## Verification

- `actionlint .github/workflows/dependency-review.yml`: passed (`0` errors).
- `python3 -m unittest tests/eng/test_release_contract.py tests/eng/test_workflow_source_closure.py tests/eng/test_dependency_graph.py tests/eng/test_dependency_handoff.py tests/eng/test_release_evidence_v2.py tests/eng/test_release_prepublish.py tests/eng/test_release_disposition.py`: passed (`506` tests run, `0` failures, `2` pre-existing skips).
- `python3 -m unittest tests/eng/test_release_contract.py -v` (re-run after self-review refinement): passed (`54/54` tests, `0` failures, `0` skips).
- `python3 eng/dependency_graph.py --root . validate --commit "$(git rev-parse HEAD)"`: passed (`ok: true`, `76` edges, `9` selectors validated).
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.ReleaseModelGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.Story124RedPhaseDefTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests`: passed (`146/146` tests, `0` errors, `0` failures, `0` skips).
- `git diff --check`, `bash eng/check-committed-files.sh --staged`, and `npx --no -- commitlint --edit <tmpfile>`: all passed cleanly.
