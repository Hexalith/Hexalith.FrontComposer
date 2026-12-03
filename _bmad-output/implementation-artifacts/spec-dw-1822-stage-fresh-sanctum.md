---
title: 'DW-1822 follow-up Stage fresh sanctum scaffolding'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A failed copy or write during First Breath can leave a partly initialized sanctum where later invocations expect complete runtime memory.

**Approach:** Build the fresh tree in private staging beside the target and publish after all work succeeds. Retain the existing handling of complete and incomplete memory, final paths, and success output.

</frozen-after-approval>

## Implementation Notes


- The generated initializer now copies and writes the entire tree inside a private staging directory under `_bmad/memory`, then renames the completed tree to its final path. The published directory keeps normal creation permissions and copied assets keep their metadata. The success lines retain their order and use the final path.
- Existing sanctums are read and validated as before. A destination that appears before publication is rejected, and an occupied destination appearing at the rename is not replaced. Portable POSIX rename can replace a foreign empty directory created between the final check and rename. Two initializers cannot trigger that case because each publishes a complete, nonempty tree.
- The write and reference-copy fault regressions initially failed because the old initializer left a partial final sanctum. They and the staging/rename race regressions now pass, together with the generated path and metadata checks.
- `run-with-temp python3 -m unittest discover -s tests/eng -p 'test_bmad_*.py'` passed 49 tests. The three shipped initializer templates match byte-for-byte, and `git diff --check` passed.

- Review follow-up: the capability index now reads the staged reference snapshot. If the private staging parent cannot be cleaned after a successful rename, the initializer warns and still reports the completed publication. Both new regressions first failed on the original staging change.
- An uncatchable process termination can leave a hidden `.sanctum-*` staging directory under `_bmad/memory`. Remove only the abandoned staging directory after confirming no initialization is running and verifying its identity. Do not remove published memory or sweep staging directories automatically.
- The same BMAD engineering command passed all 51 tests after the review follow-up. The three templates remained byte-identical.

## Review Triage Log

- **Patched:** Capability discovery scans staged copies so edits to live inputs after copy cannot affect the published index.
- **Patched:** A staging cleanup error after publication warns without reporting that the complete tree failed to initialize.
- **Documented:** The POSIX final empty-directory race and stale staging after forced termination are portability and recovery limits. Tests pin rejection before the existence check and preservation of a populated target at rename.
