---
title: 'Retry transient os.replace access and sharing errors in write_json (DW-1488)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '092ec7ad11bd6becc542bfc70a54f31cb999295e'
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

**Problem:** `write_json` in `eng/release_evidence.py` called `os.replace(staged_report, output)` once without retrying transient access, sharing, or lock violations (for example Windows antivirus scans or brief open handles holding `ERROR_ACCESS_DENIED` (5), `ERROR_SHARING_VIOLATION` (32), or `ERROR_LOCK_VIOLATION` (33)). Cross-volume `EXDEV` handling is tracked separately as DW-1533 and must remain out of scope here.

**Approach:** Add pure-stdlib `_is_transient_replace_error` and `_replace_file_with_retry` helpers in `eng/release_evidence.py`, wire `write_json(..., replace_existing=True)` through `_replace_file_with_retry` (5 attempts, exponential backoff `0.05s, 0.1s, 0.2s, 0.4s`, fail-closed parameter validation, zero retries on non-transient `OSError` including `EXDEV` and `ENOSPC`), preserve `replace_existing=False` (`os.link`) fail-closed semantics and `finally:` staging cleanup, bump `eng/release_evidence.py` `__version__` from `4.5.6` to `4.5.7`, and add comprehensive unit tests in `tests/eng/test_release_evidence_v2.py`.

</frozen-after-approval>

## Implementation Notes

- Added pure-stdlib retry constants and helpers in `eng/release_evidence.py`:
  - `_REPLACE_MAX_ATTEMPTS = 5`, `_REPLACE_BASE_DELAY_SECONDS = 0.05`, `_WINDOWS_TRANSIENT_REPLACE_WINERRORS = frozenset({5, 32, 33})`, and `_NON_TRANSIENT_REPLACE_ERRNOS`.
  - `_is_transient_replace_error(exc: OSError) -> bool`: when an integer `winerror` (excluding `bool`) is present, matches only `{5, 32, 33}` (`ERROR_ACCESS_DENIED`, `ERROR_SHARING_VIOLATION`, `ERROR_LOCK_VIOLATION`); otherwise rejects known non-transient `errno` values (`ENOENT`, `EISDIR`, `ENOTDIR`, `EEXIST`, `ENOSPC`, `EXDEV`, `EINVAL`, `EROFS`, `ENAMETOOLONG`) and retries only `PermissionError` or `errno == errno.EACCES`.
  - `_replace_file_with_retry(source, destination, *, max_attempts=5, base_delay_seconds=0.05, sleep=None)`: validates `max_attempts >= 1` (int, not bool), `base_delay_seconds >= 0` (finite real number, not bool), and callable `sleep` (defaulting at call time to `time.sleep`), retries transient `OSError`s with exponential backoff (`0.05s, 0.1s, 0.2s, 0.4s`), and re-raises immediately on non-transient `OSError`s or once attempts are exhausted.
- Wired `write_json` to call `_replace_file_with_retry(staged_report, output)` when `replace_existing=True`, leaving `replace_existing=False` (`os.link`) and `finally: staged_report.unlink(missing_ok=True)` intact.
- Bumped `eng/release_evidence.py` `__version__` from `4.5.6` to `4.5.7`.
- Added 8 unit test methods (with subtests) to `ReleaseEvidenceJsonOutputTests` in `tests/eng/test_release_evidence_v2.py` covering first-attempt success, transient `PermissionError` recovery on attempts 2/3/5, Windows `winerror` `5`/`32`/`33` recovery, exhaustion re-raising the last exception while preserving existing output and cleaning up `.tmp`, immediate failure with zero retries/sleeps on non-transient `OSError`s (`ENOSPC`, `EXDEV`, `EINVAL`, `IsADirectoryError`, `FileNotFoundError`, `NotADirectoryError`, `FileExistsError`, and non-transient `winerror` `17`/`112`/`19`), `replace_existing=False` non-overwrite semantics, fail-closed parameter validation (including overflow-safe large delay), and `_is_transient_replace_error` classification.

## Plan Change Log

- None.

## Review Triage Log

- Self-review caught one subtle edge case and fixed it before final verification:
  1. Computing backoff via `base_delay_seconds * (2 ** attempt)` could raise `OverflowError` (`int too large to convert to float`) or produce `inf` for extreme `max_attempts` / `base_delay_seconds` inputs. Switched to iterative doubling (`delay = float(base_delay_seconds)`, updating `delay = next_delay` only when `math.isfinite(next_delay)`), and added regression coverage in `test_replace_file_with_retry_validates_parameters_fail_closed`.

## Verification

- `python3 -m unittest tests/eng/test_release_evidence_v2.py -v`: passed `129/129` tests (`0` failures, `0` skips).
- `python3 -m unittest tests/eng/test_release_evidence_v2.py tests/eng/test_release_prepublish.py tests/eng/test_release_contract.py tests/eng/test_release_disposition.py tests/eng/test_release_handoff_v3.py tests/eng/test_release_attempt_ledger.py tests/eng/test_pack_release_packages.py tests/eng/test_ci_governance.py tests/eng/test_workflow_source_closure.py`: passed `346/346` tests (`0` failures, `0` skips).
- `git diff --check` and UTF-8 BOM check across all modified and created files: passed cleanly.
