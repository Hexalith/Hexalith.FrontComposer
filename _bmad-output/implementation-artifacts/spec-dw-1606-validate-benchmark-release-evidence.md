---
title: 'DW-1606 Validate benchmark release evidence'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Release preparation tolerates the benchmark process failing and accepts any file at the expected summary path. A crashed writer can leave partial output that passes into checksums and the release manifest.

**Approach:** Run the benchmark with a fresh staged output path. Admit only complete evidence consistent with a supported exit status, preserving the intentional budget-blocked candidate evidence, then publish the accepted summary atomically.

</frozen-after-approval>

## Implementation Notes

- Release preparation stages the benchmark summary in a fresh sibling workspace and checks the exit, classification and complete ordered prompt rows before publishing it atomically. Downstream checksums and manifest paths are unchanged.
- Complete budget-blocked runs still provide candidate evidence without provider spend. Crashes, unreadable or incomplete output and inconsistent status stop preparation before checksums. A previous run's summary cannot satisfy the current run.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_release_prepublish` passed all 25 tests, including genuine producer output for successful and budget-blocked runs plus interruption, corruption, and stale-output regressions.
- Review follow-up stages prompt and budget reports too. The budget status and Boolean spend authorization must agree with the subprocess exit, and the summary's corpus hash, version and ordered IDs must match the validated report. Published diagnostic filenames are unchanged. All 26 tests in the prepublish module pass after the follow-up.

## Review Triage Log

- **Patch:** Require fresh budget evidence consistent with its exit and bind summary identity to the validated prompt report.
- **Low:** Broader result-counter auditing is separate from rejecting interrupted output. The real producer supplies coherent counters on both exercised accepted paths.
- **False:** A benchmark rejection cannot continue into checksums or sealing. `cmd_prepare` calls those phases only after `phase_benchmark()` returns, and the scoped regressions assert `PhaseFailure` for rejection.
