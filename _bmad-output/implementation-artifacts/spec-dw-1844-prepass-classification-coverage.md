---
title: 'DW-1844 Cover agent-builder pre-pass classification'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Agent-builder analysis relies on pre-pass classification to select the sanctum lens, but no executable fixtures protected its stateless, memory, or autonomous boundaries.

**Approach:** Run the shipped CLI against disposable agent directories and assert both the reported type and the sanctum-lens Boolean without changing classifier behavior.

</frozen-after-approval>

## Implementation Notes

- The classification matrix covers builder logs and wake-only agents without a sanctum, memory signals with seed-only Pulse Mode, and live wake behavior from a deployed Pulse file, references, or routing. Several live wake fixtures use distinct memory signals: a runtime path, a wake script, or a memory template. The subprocess isolates the supported bare-Python path from inherited Python settings and external tokenization dependencies.
- Both installed pre-pass mirrors match the exercised script. No shipped script or CI workflow changed.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_bmad_prepass` passed 4 tests, including 20 classification subcases.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_bmad_prepass tests.eng.test_bmad_process_template tests.eng.test_bmad_init_sanctum` passed 18 tests. A direct CLI smoke test without the isolation flags also reported `autonomous` with the sanctum lens enabled for a runtime memory path and deployed `PULSE.md`.

## Review Triage Log

- **Patch:** Pair multiple independent memory signals with live wake behavior in autonomous positives.
- **Patch:** Isolate the child from Python environment/site settings and make UTF-8 output deterministic without removing script-local imports.
- **Patch:** Record an independently reproducible standalone test command.
