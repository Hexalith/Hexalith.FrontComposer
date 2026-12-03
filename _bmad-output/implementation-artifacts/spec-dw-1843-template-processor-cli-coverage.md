---
title: 'DW-1843 Cover the BMad template processor CLI'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The sanctum initializer tests execute the builder's template processor but do not assert its template rendering, runtime token, or malformed-marker behavior.

**Approach:** Exercise the shipped subprocess with isolated fixtures and assert its emitted text, metadata, and failure behavior without modifying the renderer or module CI.

</frozen-after-approval>

## Implementation Notes

- The fixtures exercise enabled and omitted branches, nested conditions including a disabled outer block, substitution after branch selection, unchanged runtime tokens, and separate stdout/file and JSON outputs. The ordinary stdout path renders UTF-8 text without metadata on stderr.
- An unmatched or mismatched marker still present after branch removal must exit 3 without new output or replacing an existing file. Both installed processor mirrors match the exercised script.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 PYTHONIOENCODING=ascii python3 -m unittest -v tests.eng.test_bmad_process_template tests.eng.test_bmad_init_sanctum` passed 14 tests. The processor subprocess uses UTF-8 regardless of the caller's stdio encoding.

## Review Triage Log

- **Patch:** Clarified that malformed-marker diagnostics apply to leftover markers after branch removal.
- **Patch:** Added the non-JSON success case, including quiet stderr, and pinned child UTF-8 output for portable tests.
