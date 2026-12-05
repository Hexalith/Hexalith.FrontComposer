# Local Happy-path sharding prototype

This is a local, pinned-source prototype for the Story 16.3 prerequisite. It
does not run, change, or replace the hosted workflow. It does not record a
migration decision.

The original compatibility helper refuses current main at `c80b1acd` because
its official tool manifest moved to 5.2.0. All three native arms therefore
use `7cec6d0ce5843082fc07f339ea140ddc47e99671`, an unchanged clean source
with official Stryker 5.1.0 and private `5.1.0-hexalith.compat.1`.

## Local replay

Use `run-with-temp` around each independent job. Check out the exact commit
and its direct Builds gitlink beneath the private `TMPDIR`. Keep reports
and logs in a fresh directory outside it. Restore the committed local tool
manifest into the private NuGet cache with `dotnet tool restore`. The
included tests load the pinned DocFX assemblies from that cache.

- Set `UseMicrosoftTestingPlatformRunner=true`, use Release, and run the
  original `python3 eng/stryker_compat.py prepare` in the clean checkout.
- For the control, use
  `python3 eng/trace-mutation-run.py -- python3 eng/stryker_compat.py run happy-path`
  and the original `verify happy-path`. Save `baseline.log`, the native
  `baseline/` output, `baseline-verified.json` and the exit code and elapsed
  seconds on one line in `baseline-exit-runtime.txt`. Run
  `validate.py --source CHECKOUT --evidence RESULTS --capture-baseline` before
  the control checkout is removed.
- From the prototype directory, invoke
  `run.py --source CHECKOUT --output RESULTS/shard-1 --shard 1` and the
  corresponding command for shard 2. Each job requires a clean checkout and
  authenticated tool build in its own scratch directory. Pass
  `--reference PROFILE` if the historical profile is not in its default
  local artifact location.
- In a separate clean checkout with an independently prepared authenticated
  tool, invoke `validate.py --source CHECKOUT --evidence RESULTS`. This checks
  the exact receipts, validates native JSON and HTML, compares mutant
  inventories and statuses, then runs the untouched finite matcher on the
  original Happy control and pooled native-ID rows.
- Run the focused rejection controls with
  `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s eng/local-happy-sharding -p 'test_*.py'`
  from the workspace root.

Invoke the Python commands above with `python3`. The profile inputs are the
retained `happy-path.log` and native report from
`artifacts/mutation/replay-3297cbdc-20261128T085616Z-prerequisites/`. The
adapter checks their hashes and joins the 2,490 measured execution intervals
to that run's own native IDs. Run `run.py --source CHECKOUT --partition-only`
to print the 11- and 18-file groups and weights of 21,342 and 21,341 measured
server-seconds. Historical weights size the shards; only new wall-clock
measurements determine the five-hour result.

The shard configurations retain the Happy test filter, per-test coverage,
two test workers and 170,000 ms allowance. Each shard disables only its
individual score break. The one Happy floor is 80%, calculated as the sum
of Killed and Timeout counts divided by the sum of Killed, Timeout,
Survived and NoCoverage counts. Ignored and verified compiler-rollback
rows do not enter the score. Error-handling and its 60% floor are untouched.

Native JSON and HTML remain unchanged. The pooled inventory is a derived
local audit, not a third native report or a new identity ledger. A generated
row shown as off-target metadata is not a second execution. Parity and
individual status differences are reported separately from finite admission,
the score floor and wall time.
