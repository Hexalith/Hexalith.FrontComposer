---
title: 'Guard fallback expiry boundary against sub-second clock drift (DW-1494)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '849711fb0e79ef75e573c94a303c26dd772a6d55'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/initiative-frontcomposer/deferred-work.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** In `eng/release_evidence.py`, `fallback_complete` samples `dt.datetime.now(dt.timezone.utc)` directly with microsecond precision and rejects only when `expiry <= now`, leaving a sub-second clock-drift ambiguity window at the `expires_at` boundary (CR-12-4-Def51 / DW-1494) where runner NTP jitter can cause an `expires_at` instant within 1 second of `now` to pass non-deterministically. Additionally, `fallback_complete` had no injectable `now` parameter for deterministic sub-second boundary testing.

**Approach:** Add a fail-closed 1-second clock-drift guard (`_FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN = dt.timedelta(seconds=1)`) and an optional keyword-only `now: dt.datetime | None = None` parameter on `fallback_complete` (and `classify_release_payload`, forwarding `now` to `fallback_complete`) in `eng/release_evidence.py`, validated and normalized to UTC via `_normalize_utc_now`. Preserve exact `approved_at < expires_at` ordering before expiry checks (`CR-12-4-Def102`), preserve exact `fallback expired on <iso>` diagnostics for `expiry <= current_now`, fail closed via overflow-safe subtraction `expiry - current_now <= _FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN` with a clear `(within sub-second clock-drift margin of <utc-now>)` diagnostic, tighten trailing-`Z` and `utcoffset()` validation in `parse_expiry` / `parse_release_timestamp`, bump `__version__` from `4.5.9` to `4.5.10`, and add thorough unit and classification tests in `tests/eng/test_release_evidence_v2.py`.

</frozen-after-approval>

## Implementation Notes

- Updated `eng/release_evidence.py`:
  - Bumped `__version__` from `"4.5.9"` to `"4.5.10"`.
  - Added `_FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN = dt.timedelta(seconds=1)`.
  - Added `_normalize_utc_now(now: dt.datetime) -> dt.datetime`, rejecting non-datetime values (`TypeError`), naive or null-offset `tzinfo` datetimes (`ValueError`), and UTC conversion overflows (`ValueError`), and normalizing aware non-UTC datetimes to UTC.
  - Tightened `parse_expiry` and `parse_release_timestamp` to normalize only a trailing `Z` (`f"{text[:-1]}+00:00" if text.endswith("Z") else text`) and verify `parsed.tzinfo is None or parsed.utcoffset() is None`.
  - Added keyword-only `now: dt.datetime | None = None` to `fallback_complete` (sampling `dt.datetime.now(dt.timezone.utc)` once when `now is None` to preserve existing clock-mock contracts) and `classify_release_payload` (eagerly normalizing `now` when supplied and forwarding it to `fallback_complete`).
  - Kept `if approved_at >= expiry:` ahead of expiry checks (`CR-12-4-Def102`), kept `if expiry <= current_now:` returning `fallback expired on {expiry.isoformat()}`, and added `if expiry - current_now <= _FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN:` returning `fallback expired on {expiry.isoformat()} (within sub-second clock-drift margin of {current_now.isoformat()})`.
- Updated `tests/eng/test_release_evidence_v2.py`:
  - Added `ReleaseTimestampParsingTests.test_parse_expiry_preserves_fractional_seconds_across_timezones_and_rejects_leap_seconds` covering `Z`, `+00:00`, `+02:00`, `-05:00` fractional-second UTC conversion, leap-second rejection, and naive fractional-second rejection.
  - Updated `ReleaseEvidenceCliInputTests.test_fallback_expiry_preserves_order_expiration_and_stale_approval_diagnostics` to align its positive boundary and 365-day stale-approval check with `_FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN` while explicitly asserting the drift-margin rejection.
  - Added `ReleaseEvidenceCliInputTests.test_fallback_expiry_subsecond_clock_drift_boundary_fails_closed` covering exact expiry, past expiry, `+1us` / `+500ms` / `+999_999us` / `+1s` fail-closed drift rejections, `+1s+1us` / `+2s` acceptances, fractional-second offsets (`Z`, `+02:00`, `-05:00`), non-UTC injected `now`, `CR-12-4-Def102` ordering precedence inside the drift window, ahead-of-clock approval inside the drift window, `dt.datetime.max` non-overflow behavior, and naive/null-offset `now` rejection.
  - Added `ReleaseEvidenceCliInputTests.test_classify_release_payload_blocks_fallback_within_subsecond_drift_margin` covering end-to-end `classify_release_payload(..., now=...)` blocking within 500ms, accepting at 1s + 1us, and rejecting naive `now`.

## Plan Change Log

- None.

## Review Triage Log

- Self-review verified four edge cases before committing:
  1. Using `expiry - current_now <= _FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN` instead of `expiry <= current_now + _FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN` prevents `OverflowError` when `current_now` is within 1 second of `dt.datetime.max` (`9999-12-31T23:59:59.500000+00:00`).
  2. Sampling `dt.datetime.now(dt.timezone.utc)` only inside `fallback_complete` when `now is None` preserves single-sample clock behavior (`clock.now.assert_called_once_with(dt.timezone.utc)`) across all existing readiness tests.
  3. Checking `approved_at >= expiry` before both `expiry <= current_now` and the sub-second drift margin preserves `CR-12-4-Def102` even when both timestamps sit inside the 1-second drift window.
  4. Checking `now.utcoffset() is None` alongside `now.tzinfo is None` in `_normalize_utc_now`, `parse_expiry`, and `parse_release_timestamp` rejects custom `tzinfo` implementations that do not define a concrete UTC offset.

## Verification

- `python3 -m py_compile eng/release_evidence.py tests/eng/test_release_evidence_v2.py`: exited `0`.
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_release_evidence_v2.ReleaseTimestampParsingTests tests.eng.test_release_evidence_v2.ReleaseEvidenceCliInputTests.test_fallback_expiry_preserves_order_expiration_and_stale_approval_diagnostics tests.eng.test_release_evidence_v2.ReleaseEvidenceCliInputTests.test_fallback_expiry_subsecond_clock_drift_boundary_fails_closed tests.eng.test_release_evidence_v2.ReleaseEvidenceCliInputTests.test_classify_release_payload_blocks_fallback_within_subsecond_drift_margin`: passed `8/8` (`OK`).
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_release_evidence_v2.py tests/eng/test_release_prepublish.py tests/eng/test_release_contract.py tests/eng/test_release_disposition.py tests/eng/test_workflow_source_closure.py tests/eng/test_dependency_graph.py tests/eng/test_dependency_handoff.py`: passed `509` tests (`OK (skipped=2)` — 2 Windows-only subtests in `test_dependency_graph.py`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Governance.ReleaseModelGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.Story124RedPhaseDefTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests`: passed `146/146` (`0` errors, `0` failed, `0` skipped).
