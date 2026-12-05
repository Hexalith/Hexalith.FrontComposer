---
title: 'Local Happy-path mutation sharding prototype'
type: feature
ticket: ''
created: '2026-12-05'
status: built
baseline_revision: 'c80b1acd382e46813ab653aa614ba6aa54a91642'
route: full
route_source: pinned
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [eng/stryker_compat.py, eng/validate-stryker-reports.ps1, eng/check-mutation-triage.py]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** An unsharded Happy-path worker exhausted its six-hour hosted window, leaving no native report for the Story 16.3 prerequisite.

**Approach:** Run two runtime-balanced, disjoint file shards and a complete unsharded control on one exact commit. Local parity is demonstrated by independently verified native artifacts, one occurrence of every baseline-owned mutant, a combined score and explicit status and timing outcomes.

## Boundaries & Constraints

**Always:** Retain private Stryker inputs, MTP test filter, per-test coverage, two workers and per-mutant timeouts. Happy-path has one 80% floor. Error-handling and its 60% floor, strict validation, finite admission and lifecycle are unchanged.

**Never:** Change the published workflow, push, dispatch a hosted run, perform migration work or close G-3. Do not mix source commits, silently rebind native IDs or waive a failed check.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected output |
| --- | --- | --- |
| Complete | Exact baseline plus two nonoverlapping shards | Report parity, all status changes, combined counts and separate wall times |
| Incomplete | Missing, additional or duplicated mutant, wrong-owner execution or partial report | Reject inventory |
| Untrusted | Different source, config, build, binary or report bytes | Reject provenance |

</frozen-after-approval>

## Code Map

- `eng/stryker_compat.py` authenticates the pinned build and unchanged unsharded worker. Extend it only through a standalone local adapter.
- `eng/trace-mutation-run.py` preserves exits and cancellation. The prototype uses it for each arm.
- `eng/validate-stryker-reports.ps1`, `eng/mutation-artifact-policy.ps1` and `eng/check-mutation-triage.py` define strict report and finite admission. Leave their production paths untouched.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-happy-path.json` supplies the exact worker options. The manifest supplies scope, score floors and triage limits.
- `artifacts/mutation/replay-3297cbdc-20261128T085616Z-prerequisites/` contains a complete native run for measured file weights, not current parity.

## Tasks & Acceptance

- [x] `eng/local-happy-sharding/run.py` derives an exact file partition, authenticates the exact source/build and captures native reports, invocations, completion digests and runtimes.
- [x] `eng/local-happy-sharding/validate.py` checks originals and both provenance layers, proves exact-once ownership, calculates the count-weighted score and reports strict and finite verdicts separately.
- [x] `eng/local-happy-sharding/test_validate.py` covers missing and duplicate mutants, owner violations and provenance mismatches.
- [x] `artifacts/happy-path-sharding-7cec6d0c/` retains summaries and reports outside scratch. Record the current-main pin refusal and CiCd delivery requirements.

- When both shard configurations are derived, their positive file selectors shall be disjoint and shall cover the existing target files.
- When all three workers finish, the validator shall verify each native JSON/HTML pair and report elapsed time for each shard against 18,000 seconds.
- When scoring the shards, the validator shall apply 80% to the sum of detected counts divided by the sum of valid counts, with pinned native semantics.
- Where the pinned runner prints before-filter metadata, the validator shall retain it in the native artifacts and distinguish it from owned inventory, without accepting out-of-shard execution.
- If source, provenance, scope, status admission or a required report does not verify, the result shall distinguish that failure from a passing local prerequisite.

## Implementation Notes

- The parent has already run the exact-main baseline preflight (official tool pin refusal) and started the exact 7cec6d0c unsharded baseline using the original helper. The parent owns the native process orchestration and retained report summary. Implement the adapter and verifier promptly for the parent to launch the shards while the baseline runs. Do not start a second baseline. Notify the parent as soon as the shard invocation CLI is available.
- Use report and debug log from the historical artifact directory above for allocation only. For each native ID match earliest ordinary `Testing mutant(s) [ID] with active mutation ID: ID` or static isolation fallback `Wrote mutant ID ID to memory-mapped file`, then `Test run for ID:`; join same-run IDs to file paths. That covers exactly 2,490 executed mutants and produces 21,342 and 21,341 measured test-server seconds with descending weight, path tie, then assign to least (load, file count, shard index). Zero-duration samples are valid. NoCoverage and non-executed metadata add no measured work.
- Scope all tracked eligible Parsing/Transforms .cs paths. For shard invocation preserve every option except replace positive mutate globs by owned explicit paths (keep every exclusion) and disable the *per-shard* CLI break gate (the aggregate applies the original 80; the unsharded control keeps all original thresholds). Use original wrapper authenticated tool/build and its break-on-initial-test-failure option. Keep native JSON/HTML unmodified. An execution check must rederive expected config and receipt and bind report files and process exit separately. Preserve Error-handling files byte-for-byte.
- The strict PowerShell script supports running the unchanged check on the unsharded Happy control via a derived Happy-only manifest under ignored scratch and `-RequireCompatibilityProvenance`. The two shards have their own distinct provenance, not a fabricated baseline receipt for the aggregate. Check strict status/scope/triage counts, exact compiler metadata shape and publication policy on verified shard/aggregate inputs. Feed the aggregate inventory with actual IDs, not rebinding, to unchanged finite `load_metadata` and `inspect_report`. Any failure remains a failed gate. Local parity must distinguish inventory, status, score, time and finite verdicts.
- Keep out-of-shard nonexecuted metadata observable. Historical Stryker emits 316 out-of-target rows in FrontComposerGenerator.cs, including Ignored (exact mutate-filter reason) and qualified CompileError; within the two shard groups similar raw rows may be present on the nonowner. Do not count these twice. Use canonical source/span/mutator/replacement for parity and native IDs unchanged for admission; duplicate native IDs within any report reject.

- The current-main attempt failed closed on the official pin mismatch. All native parity arms target the same compatible 7cec6d0c commit. The first compatible baseline failed its unchanged initial tests because the scratch NuGet cache lacked the pinned DocFX tools. The corrective replay performs the original hosted workflow's documented `dotnet tool restore` step in every private cache, with no source or filter changes.
- The unchanged lifecycle property script passed 10,000 sequences on the experimental source, with one passing property, seed `15485863,32452843,0` and successful artifact validation. The original process, tool, publication and finite test suites passed 103 controls.

- The three corrected native workers exited 0 on the same clean commit. The independently rebuilt compatibility receipt and all native artifact bindings matched. The shard union matched all 3,618 owned baseline rows once, with 340 additional out-of-target compiler/filter metadata rows witnessed separately in each report. No native IDs were rebound.
- Native wall times were 06:51:09 for the complete baseline, 03:50:42 for shard 1 and 03:29:50 for shard 2. Baseline score 2,101/2,562 (82.01%). Sharded score 2,099/2,562 (81.93%). Three statuses changed from Killed: two to Survived and one to Timeout.
- The verifier reported the expected no-go when real data failed the unchanged checks. Baseline strict validation passed. Sharded strict validation refused three timeouts against a reviewed ceiling of two. Finite admission refused both outputs, with 1,174 baseline and 1,165 aggregate rejected observations. This is measured output, not a request to change allowances.
- [Evidence summary](../../artifacts/happy-path-sharding-7cec6d0c-restore/summary.md) and [row-level validation](../../artifacts/happy-path-sharding-7cec6d0c-restore/validation.json) retain the result, native artifact links and delivery boundary.

- Actual-report controls passed for removed row, repeated native ID, repeated canonical identity under a different ID, and a mismatched source receipt with a recomputed self-digest. The optional helper’s first invocation needed its current ownership argument. The corrected focused replay exited 0 without rerunning or altering the native workers.

## Plan Change Log

## Review Triage Log

Quick review verdicts: 0 high, 3 medium, 2 low, 1 false, 0 maybe-false.

| Finding | Verdict | Route and evidence |
| --- | --- | --- |
| Q1, user edits and gitlinks appear in staged review diff | false | Attribution refuted. The snapshot diff deliberately includes the existing dirty workspace. The same paths were modified before any prototype changes, the index is unchanged, and the prototype never changed a gitlink or the existing test. |
| Q2, runner could resolve a different Builds catalog | medium | Patch. Exact Git cleanliness alone permits an uninitialized gitlink, and the project permits sibling catalogs. Require the exact clean direct catalog at execution. The three stored workers used the catalog pinned by 7cec6d0c, as their clean checkout and build logs show. Independent verification does not build FrontComposer. |
| Q3, rewriting both local retained bytes and a self-digest can impersonate capture | low | No patch. This local artifact contract trusts the producer capture, compares original baseline bytes before cleanup, and independently verifies source/config/tool. It is not a signature against someone replacing both evidence and receipt. An independent hosted publication/transport anchor is a delivery requirement, not a local signature service. The real negative control also rejects source receipt tampering after recomputing its self-digest. |
| Q4, an incomplete native test index can pass | medium | Patch. The pre-review parser only required a nonempty object. The three raw reports each have 176 test files, 1,794 distinct native test IDs and no dangling tests, allowing direct test-inventory shape and parity verification. |
| Q5, effective-options failure can still report provenance passed | medium | Patch. Separate authenticated receipts from the final verified provenance verdict. Check the logged ignore-method shape and count as well as the exact already-bound config, since the debug report omits regex source text. |
| Q6, five-hour equality is accepted | low | Patch. The comparator used <= while the approved requirement is strictly less than 18,000 seconds. Neither measured shard falls near the boundary. |

The execution preflight now verifies the direct Builds import. The verifier checks semantic test inventories and their per-run coverage references, proves effective options before passing provenance, and rejects elapsed time equal to the limit. All 26 focused controls passed. Re-reading the unchanged native reports after review reproduced every gate verdict and all four actual-report rejection controls. No review finding was deferred. The code is built locally and left uncommitted under the repository's preservation instructions. Story 16.3 and G-3 were not modified.

## Design Notes

Current main rejects private tool preparation because its official tool manifest is 5.2.0. Use the clean 5.1.0-compatible source `7cec6d0ce5843082fc07f339ea140ddc47e99671` for all three arms. The result cannot qualify current main. Out-of-shard metadata is neither dropped from native evidence nor attributed to a second owner.

## Verification

- `run-with-temp python3 -m unittest discover -s eng/local-happy-sharding -p 'test_*.py'` checks fail-closed controls.
- `run-with-temp` native baseline and shard jobs use clean copies of the shared source SHA and separately retained outputs.
- Recheck the existing strict report, publication, finite admission and tool compatibility suites without workflow or Error-handling edits.
