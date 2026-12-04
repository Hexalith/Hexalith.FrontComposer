---
title: 'DW-2008 Reject incomplete runtime sanctums on wake'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A generated wake script accepts an incomplete runtime sanctum whenever CREED and MEMORY happen to exist. It can announce Waking or Pulse and start printing identity content before detecting a missing or unreadable file.

**Approach:** Route only an absent sanctum to First Breath. Before announcing a successful mode, read the six required identity files and, in Pulse Mode, PULSE. An incomplete or unreadable identity must exit nonzero with actionable diagnostics and no partial identity output or changes to the saved memory.

</frozen-after-approval>

## Implementation Notes

- Check whether a directory entry exists at the runtime sanctum location without following the last link. A genuinely absent entry retains the First Breath response. A broken or non-directory entry is reported as incomplete instead of triggering initialization.
- Check and read each required UTF-8 identity file once before emitting a successful mode. Report missing, non-regular, or unreadable files on stderr without showing partial file contents. The normal response keeps the original load order, and Pulse additionally requires `PULSE.md`.
- Keep all three shipped wake templates synchronized. The change does not edit memory, configuration, or scheduling.
- The generated-script fixture reproduced four failures against the original template before implementation. `run-with-temp python3 -m unittest -v tests/eng/test_bmad_wake.py` now passes eight tests, including the non-directory and dangling-link cases, and the scoped Git whitespace check passes.
- Review found two boundary cases and an activation gap. Walk `_bmad`, `memory`, and the final sanctum entry in order to distinguish a broken link from a missing directory. Emit UTF-8 explicitly on the CLI so a caller's legacy output encoding cannot interrupt a valid identity. The generated bootloader now stops on a nonzero wake result before selecting a mode or adopting identity.
- The three review regressions reproduced on the first implementation. The focused run now passes all 11 tests. These cover the two dangling ancestor positions, non-ASCII output with an ASCII stream default, bootloader abort routing for memory and autonomous variants, and both asset mirror sets.

## Review Triage Log

- Medium, patched — only a truly missing path enters First Breath. Dangling memory or project-metadata links now report incomplete state.
- Medium, patched — both rendered bootloaders stop on a nonzero Wake exit instead of adopting missing identity or routing to a mode.
- Low, patched — the Wake CLI emits UTF-8 even when the environment defaults to ASCII. Regression covers non-ASCII identity with all output intact.
