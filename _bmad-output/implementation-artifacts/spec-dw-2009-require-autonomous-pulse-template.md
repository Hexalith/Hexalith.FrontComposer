---
title: 'DW-2009 Require a Pulse seed for autonomous sanctums'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A generated autonomous initializer can omit the Pulse template from its seed list and still report successful initialization, leaving its runtime Pulse file unavailable.

**Approach:** Bind the archetype's Pulse requirement independently of the seed list. Reject an omitted or unavailable Pulse seed before publishing a fresh autonomous sanctum. Validate the required runtime file without modifying existing memory, and leave interactive initialization unchanged.

</frozen-after-approval>

## Implementation Notes

- The initializer uses the builder's existing `--true pulse` render condition to require `PULSE.md`. The seed list still supplies the file, but cannot make it optional. All three template and substitution-guide mirrors match.
- Fresh initialization checks the declaration and asset before creating a sanctum. Existing complete autonomous memory remains idempotent without build assets, while an omitted declaration cannot excuse missing runtime Pulse state. Interactive initialization still works without Pulse, and stateless generation still omits the initializer.
- The bootloader and initializer use the same archetype condition. A joined fixture renders both with Pulse enabled and confirms that the initializer rejects an omitted seed even though the bootloader exposes Pulse Mode.
- Staging explicitly reads and writes UTF-8 seeds and uses UTF-8 for the generated capability index, matching the existing identity checks. An otherwise ASCII fixture reproduces failure on a non-ASCII Pulse seed under the C locale before the staging change, then verifies initial publication and idempotent rerun.
- The undeclared-Pulse regressions failed on the old initializer for both fresh and existing memory. `run-with-temp python3 -m unittest tests/eng/test_bmad_init_sanctum.py tests/eng/test_bmad_process_template.py` passed all 25 cases including the template and guide mirror check.

## Review Triage Log

- Medium, patched — fresh identity seed staging explicitly uses UTF-8. A restrictive C locale reproduced the former failure and now preserves non-ASCII Pulse through initialization.
- Low, patched — the guide requires a common Pulse condition for both generated files. The joined fixture and the mirror check cover this declaration, without reverse-engineering agent type from the rendered initializer.
