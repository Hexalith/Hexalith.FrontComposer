---
title: 'Handle cross-volume os.replace failures in write_json (DW-1533)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '6069d271a35cc54ecefb2b38d23207ed1215e286'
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

**Problem:** `write_json` and `_replace_file_with_retry` in `eng/release_evidence.py` previously staged temporary files using the unresolved `output.parent` path and had no cross-volume (`errno.EXDEV` / Windows `ERROR_NOT_SAME_DEVICE` `winerror == 17`) recovery path. On Windows agents (or setups with cross-volume junctions, symlinks, or separate staging/output volumes), `os.replace` or `os.link` can fail with `EXDEV` / `winerror == 17`.

**Approach:** Stage `write_json` temporary files in `output.parent.resolve()` while keeping `output` as the exact target path (avoiding cross-volume staging across parent directory junctions/symlinks without ever following a symlink at `output` itself), add pure-stdlib `_is_cross_device_replace_error` and `_replace_across_devices` helpers wired into `_replace_file_with_retry` for a bounded single-hop destination-volume restage (inheriting DW-1488's transient access/sharing retry protection on the destination volume, skipping transient sleep delays on the cross-device hop, and failing closed when same-parent replace still raises `EXDEV`/`winerror 17` or when `source` is not a regular file), bump `eng/release_evidence.py` `__version__` from `4.5.7` to `4.5.8`, and add thorough unit tests in `tests/eng/test_release_evidence_v2.py`.

</frozen-after-approval>

## Implementation Notes

- Added pure-stdlib cross-device classification and bounded single-hop restaging in `eng/release_evidence.py`:
  - `_WINDOWS_CROSS_DEVICE_WINERROR = 17` (`ERROR_NOT_SAME_DEVICE`) and `_is_cross_device_replace_error(exc: OSError) -> bool`: when an integer `winerror` (excluding `bool`) is present, matches only `17`; otherwise matches `errno.EXDEV` (excluding `bool`). Strictly disjoint from `_is_transient_replace_error`.
  - `_replace_across_devices(source, destination, *, original_error, max_attempts, base_delay_seconds, sleep)`: fails closed immediately with `original_error` when `source.parent.resolve() == destination.parent.resolve()` (e.g., single-file bind mounts or unresolvable same-volume `EXDEV`, preventing pointless copies or non-atomic truncation of `destination`) or when `source` is not a regular file per `stat.S_ISREG(source.lstat().st_mode)` (preventing symlink dereferencing). Otherwise creates a fresh unique `.tmp` file via exclusive binary open (`"xb"`) in `destination.parent.resolve()`, copies exact bytes via `shutil.copyfileobj` + `flush()` + `os.fsync()`, invokes `_replace_file_with_retry(restaged, destination, ..., allow_cross_device_fallback=False)` (inheriting transient `PermissionError` / `winerror {5, 32, 33}` retry backoff), always unlinks `restaged` in `finally:`, and unlinks `source` in `finally:` once the replacement succeeds (preserving `source` on failure for direct callers while `write_json`'s own `finally:` cleans up its staged report).
  - `_replace_file_with_retry(..., allow_cross_device_fallback: bool = True)`: validates `allow_cross_device_fallback` is a `bool`, triggers `_replace_across_devices` immediately with zero transient sleep delays on cross-device errors when enabled, and fails closed without recursion when `allow_cross_device_fallback=False`.
  - `write_json`: stages `.release-evidence-<hex>.tmp` in `output.parent.resolve()` while keeping `output` as the exact target path for both `_replace_file_with_retry(staged_report, output)` (`replace_existing=True`) and `os.link(staged_report, output)` (`replace_existing=False`).
- Bumped `eng/release_evidence.py` `__version__` from `4.5.7` to `4.5.8`.
- Extended `ReleaseEvidenceJsonOutputTests` in `tests/eng/test_release_evidence_v2.py` with invalid `allow_cross_device_fallback` parameter-validation subtests and 5 new test methods covering `_is_cross_device_replace_error` classification, cross-volume `EXDEV` and `winerror=17` recovery (including >128 KiB multi-chunk UTF-8 byte integrity, `os.fsync`, zero sleeps, and zero leftover temp files), cross-volume restaging combined with destination-volume transient `PermissionError`/`winerror=32` retries, unresolvable same-parent/bind-mount/disabled-fallback/copy-`ENOSPC` fail-closed behavior without recursion or destination corruption, and symlink safety (destination symlinks, symlink sources, symlinked parent directories for both `replace_existing=True` and `replace_existing=False`, and live/dangling destination symlinks).

## Plan Change Log

- None.

## Review Triage Log

- Self-review caught and hardened three edge cases before final verification:
  1. Checking `stat.S_ISREG(source.lstat().st_mode)` before opening `source` in `_replace_across_devices` prevents dereferencing symlink sources or blocking on non-regular files (directories/FIFOs) without leaking any temp file in `destination_dir`.
  2. Gating `source.unlink(missing_ok=True)` in `_replace_across_devices`'s `finally:` on `replaced == True` preserves `os.replace` failure semantics for direct callers (never destroying a caller's input file when destination replacement fails) while still removing `source` on cross-volume success and cleaning up `staged_report` via `write_json`'s own `finally:` on any failure.
  3. Added explicit symlink-safety assertions in `test_cross_volume_restage_and_write_json_symlink_safety` for both dangling destination symlinks under `replace_existing=False` and live destination symlinks under `replace_existing=True`.

## Verification

- `python3 -m unittest tests/eng/test_release_evidence_v2.py -v`: passed `134/134` tests (`0` failures, `0` skips).
- `python3 -m unittest tests/eng/test_release_evidence_v2.py tests/eng/test_release_prepublish.py tests/eng/test_release_contract.py tests/eng/test_release_disposition.py tests/eng/test_release_handoff_v3.py tests/eng/test_release_attempt_ledger.py tests/eng/test_pack_release_packages.py tests/eng/test_ci_governance.py tests/eng/test_workflow_source_closure.py`: passed `351/351` tests (`0` failures, `0` skips).
- `git diff --check` and UTF-8 BOM check across all modified and created files: passed cleanly.
