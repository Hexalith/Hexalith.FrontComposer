---
title: 'Bound NuGet availability polling to one shared global deadline (DW-1740)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '40b5e5f523ef20c36fd0c466d1c92b73a0e339f4'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/implementation-artifacts/spec-remove-author-signing-requirement.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** In `.github/workflows/release-evidence.yml`, step `Download NuGet bytes and verify exact publication` assigns each of the eight sequential package downloads a fresh 12-minute polling deadline (`deadline = time.monotonic() + 12 * 60`) inside `for row in rows:` under a 40-minute job timeout (`timeout-minutes: 40`). Under repeated NuGet unavailability, sequential polling can consume up to 96 minutes and cause GitHub Actions to terminate the job before `published-byte-comparison.json`, `partial-publish-incident.json`, `ledger-record.json`, and the verification evidence artifact are persisted.

**Approach:** Hoist one shared monotonic global polling deadline (`poll_budget_seconds = 15 * 60` = 900s, reserving 25 minutes out of the 40-minute job timeout for setup, post-checks, incident persistence, ledger composition, and artifact upload) ahead of `for row in rows:` in `.github/workflows/release-evidence.yml`, clamp every `urllib.request.urlopen` timeout (`min(60, remaining)`) and every backoff sleep (`poll_interval_seconds = 30`, skipping dead sleeps when `remaining <= poll_interval_seconds`) so neither can overshoot the global deadline, fail remaining packages immediately once `remaining <= 0`, handle transient `http.client.HTTPException` within the bounded retry loop, and keep the DW-1739 `try / except / finally` incident-guarantee wrapper intact. Authorize the updated `.github/workflows/release-evidence.yml` canonical LF blob in `eng/dependency-graph-policy.json` (`evaluator_authorizations.post_release`) while preserving all historical rows and leaving `.github/workflows/ci.yml`, `.github/workflows/release.yml`, and Builds execution pins untouched. Add offline end-to-end execution tests in `tests/eng/test_release_contract.py` exercising the verbatim workflow step with stubbed monotonic time, sleep, and `urlopen`.

</frozen-after-approval>

## Implementation Notes

- Updated `.github/workflows/release-evidence.yml` (preserving the exact `Hexalith/Hexalith.Builds` checkout ref `360a2b9c4e96809365a7de785be9a68152d5ac28`, all governance-pinned checks, DW-1739 incident-guarantee wrapper, and no `|| true` or `continue-on-error`):
  - Hoisted `poll_budget_seconds = 15 * 60`, `poll_interval_seconds = 30`, `request_timeout_seconds = 60`, and `polling_deadline = time.monotonic() + poll_budget_seconds` before `for row in rows:`.
  - Added top-of-loop remaining-budget check (`remaining = polling_deadline - time.monotonic(); if remaining <= 0: fail(...); break`) so already-exhausted budget fails remaining packages immediately without issuing further network requests or sleeps while still accounting for symbol assets in `expected_assets`.
  - Clamped each `urllib.request.urlopen(url, timeout=request_timeout)` call with `request_timeout = min(request_timeout_seconds, remaining)` so no slow/hanging socket read can overshoot `polling_deadline`.
  - Checked remaining budget after retryable HTTP 404 and transient network/`http.client.HTTPException` errors; when `remaining <= poll_interval_seconds`, fails immediately with explicit `global polling budget exhausted` detail instead of dead-sleeping past or to the deadline, and otherwise sleeps `min(poll_interval_seconds, remaining)`.
  - Preserved fast-fail behavior on non-404 `HTTPError` responses without sleeping.
- Updated `eng/dependency-graph-policy.json`: inserted the ordinally sorted `evaluator_authorizations.post_release` row for the updated `.github/workflows/release-evidence.yml` canonical LF blob SHA-256 (`0bcf6f92c34f145251c7e0bcfec11ab8133dfe75863823bbb3f97b3ece6104cd`, `closure_digest = dd6996ee42078e10d7d0a6812512aeba6bfed5d876b6e86ea9afa96da385c4ca`) with unchanged `reusable` / `actions` coordinates, preserving all 8 historical `post_release` rows (total 9 rows) and CRLF line endings without a UTF-8 BOM.
- Added offline end-to-end tests in `tests/eng/test_release_contract.py` (`ReleaseEvidenceWorkflowIncidentTests`):
  - `test_reconcile_nuget_polling_shares_one_global_deadline_across_all_eight_packages`: proves all 8 unavailable packages share one 900s global deadline, never overshoot via sleep or `urlopen` timeout, write both `published-byte-comparison.json` and `partial-publish-incident.json`, and compose a `non-compliant` ledger record with `partial_publish_incident: true`.
  - `test_reconcile_nuget_polling_clamps_timeout_and_fails_remaining_packages_fast_after_exhaustion`: proves `urlopen` timeout is clamped below `60s` to remaining budget on slow requests and packages 1..7 fail immediately with zero network calls or sleeps once the global budget is exhausted.
  - `test_reconcile_nuget_polling_succeeds_after_transient_retries_within_global_budget`: proves transient HTTP 404, `URLError`, and `http.client.IncompleteRead` retries within the shared global budget still verify all 8 packages cleanly with `status == "verified"` and no incident record.
  - `test_reconcile_nuget_polling_fails_immediately_on_non_404_http_error`: proves non-404 HTTP errors fail fast without sleeping while remaining packages still verify and emit a typed incident.

## Plan Change Log

- None.

## Review Triage Log

- Self-review verified four edge cases before committing:
  1. Breaking out of the `while True:` polling loop (rather than `continue`ing `for row in rows:`) preserves `.snupkg` symbol accounting in `expected_assets` so budget exhaustion does not emit spurious GitHub inventory-mismatch errors.
  2. Skipping `time.sleep` when `remaining <= poll_interval_seconds` prevents both deadline overshoots and pointless dead sleeps that wake at `remaining == 0` without time for a follow-up request.
  3. Catching `http.client.HTTPException` alongside `(OSError, TimeoutError, urllib.error.URLError)` keeps truncated/disconnected HTTP reads inside the bounded retry loop rather than aborting remaining packages via the outer `except Exception`.
  4. Guarding `sitecustomize.py` test stubs on `sys.argv and sys.argv[0] == "-"` prevents test clock/network overrides from leaking into child helper subprocesses (`eng/release_contract.py`, `eng/release_disposition.py`, `eng/release_evidence.py`).

## Verification

- `actionlint .github/workflows/release-evidence.yml`: exited `0` with no diagnostics.
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_release_contract.ReleaseEvidenceWorkflowIncidentTests`: passed `9/9` test methods (all subtests green).
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_workflow_source_closure.py tests/eng/test_release_contract.py tests/eng/test_release_evidence_v2.py tests/eng/test_release_disposition.py tests/eng/test_release_prepublish.py tests/eng/test_dependency_graph.py tests/eng/test_dependency_handoff.py`: passed `500` tests (`OK (skipped=2)` — 2 Windows-only subtests in `test_dependency_graph.py`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Governance.ReleaseModelGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.Story124RedPhaseDefTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests`: passed `146/146` (`0` errors, `0` failures, `0` skips).
- Post-commit `python3 eng/dependency_graph.py --root . validate --commit HEAD` and `python3 eng/dependency_graph.py --root . diff --event push --event-base HEAD~1 --candidate HEAD`: verified clean.
