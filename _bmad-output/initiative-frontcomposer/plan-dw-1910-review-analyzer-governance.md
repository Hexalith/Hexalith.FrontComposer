---
title: 'Preserve partial analyzer-governance process output (DW-1910)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: 'e5a3614f8c16326fb9884ddd98971816b37707ea'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/implementation-artifacts/spec-analyzer-governance-reliability.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The independent follow-up to the analyzer-governance reliability story is still pending. Its bound on detached process output can discard diagnostics already read from either redirected stream if a writer holds the stream open past cleanup.

**Approach:** Review the retained governance behavior and preserve already captured child output without extending the cleanup deadline. A detached writer that keeps both pipes open must still time out with the preceding stdout and stderr intact.

</frozen-after-approval>

## Implementation Notes

Reviewed the analyzer governance reliability story through `1610415e95d869ad4f67565be19e0db2cd8f18e4` and `d0dbc2cecb1c37e244e7fb540c53fcfef0b745a0` against current code. The required MTP identities still have to report passing outcomes, the Release build proofs distinguish their argument vectors, and the hidden-control probes now run under `GovernanceBuild`. The packaged-consumer runner already drains both pipes concurrently and handles caller cancellation.

The governance process runner now captures text incrementally in separate buffers. That lets it snapshot output on timeout or cancellation even when a detached child keeps its pipes open. The existing deadline, cleanup grace, and exception types remain unchanged. The runner explicitly disposes the redirected readers when it exits. [Process.Close behavior](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.close)

## Review Triage Log

- Medium, patched: `ReadToEndAsync` could not expose diagnostics read before EOF; a held-open stdout or stderr pipe therefore returned no captured diagnostics. Extended the existing detached-writer test to require both actual output lines as well as a bounded failure.
- Superseded: the old EventStore pin check hard-coded the 3.99.0 tuple. Commit `cd1a01d3f589cefc1b219569e0fca0c47c54316c` removed that check.
- Pre-existing, unchanged: the suppression census records 84 attributes, but the scanner detects 85. The same parity failure on the exact starting revision is independent of the process-runner fix.

- Independent quick review found no defects in the runner changes.

## Verification

- Red: a disposable .NET 11 probe compiled the baseline runner unchanged, timed out with the detached-pipe cleanup diagnostic, and exited 1 because both actual output lines were absent.
- Green: `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1 --no-restore --disable-build-servers` passed with 0 warnings and 0 errors. Native xUnit `-class "*GovernanceProcessRunnerTests"` passed 5/5, and `-method "*AnalyzerPolicy_SolutionBuildArguments_ForceRecommendedWithoutWeakeningWarnings"` passed.
- `python3 -m unittest discover -s tests/eng -p 'test_ci_governance.py'` passed 10/10.
- Native xUnit `-method "*AnalyzerPolicy_GovernanceContract_FailsClosed"` failed before and after the change, with suppression-attribute census drift (84 recorded, 85 observed). The baseline run used a disposable checkout at the exact starting revision. No analyzer policy or suppression was edited.
