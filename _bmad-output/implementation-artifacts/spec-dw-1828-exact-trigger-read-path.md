---
title: 'DW-1828 follow-up Identify exact synthetic Read evidence'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A Read-tool path containing the generated skill name can satisfy the trigger detector without referring to the synthetic file staged for that query.

**Approach:** Bind Read evidence to the exact synthetic manifest staged under the query working directory. Count native absolute paths and paths relative to that working directory, reject redirected and unrelated paths, and leave the explicit skill invocation signal unchanged.

</frozen-after-approval>

## Implementation Notes

- `run_triggers.py` carries the actual query working directory, synthetic directory, and staging identities into detection. The synthetic stage writes only `SKILL.md`, so a Read counts only at that path when it still names the staged directory and manifest. Skill-tool evidence still compares the decoded name directly.
- `test_trigger_evidence.py` exercises the per-query runner with a local stub, including a custom adapter discovery directory and Read-tool name, native absolute and relative paths, other files, near matches, traversal, aliases, and replacement. `test_trigger_detection.py` retains standalone self-checks with a disposable manifest. `platform-adapter.md` records the resulting evidence rule. All four files are mirrored across the three shipped skills.
- Under `run-with-temp`, the three focused trigger test modules passed 123 tests independently in each mirror, and the standalone detection self-check passed for each mirror. Against an isolated copy of the prior runner, both new lookalike and other-file cases incorrectly scored a trigger, as expected. No external adapter was called.
- Review follow-up: Read evidence also verifies the original query working directory identity, including in stdout mode. The absolute and relative replacement-directory regressions failed before this check and passed afterward. The tests also reject a hard-link alias and accept a valid explicit Skill invocation following an invalid Read. Read matching proves path identity, not untouched file bytes. All three full eval-runner mirror suites passed 253 tests each, and their detection self-checks passed. Native Windows-specific path forms were not run in this Linux workspace.

## Review Triage Log

- **Patched:** Read evidence checks the original per-query workspace identity, even with stdout transcripts. Moving the original manifest into a replacement workspace cannot validate that Read.
- **Patched:** A hard-link lookalike is rejected, and an invalid Read cannot mask a later valid explicit Skill event.
- **Out of scope:** The Read event establishes the staged manifest's path and identity, not bytes read at event time. Windows-specific native path branches were not exercised on this Linux run.
