---
title: 'DW-1822 Validate existing agent sanctums'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The generated initializer reports success for any existing sanctum directory, even when required runtime memory files are missing.

**Approach:** Validate the runtime file inventory before reporting success. Fail clearly on an incomplete sanctum without overwriting existing memory, and keep complete sanctums idempotent.

</frozen-after-approval>

## Implementation Notes

- The initializer checks the six waking identity files plus any additional configured outputs such as `PULSE.md`. A partial sanctum exits nonzero, names missing files, and leaves saved memory unchanged.
- Fresh initialization checks configured template inputs and required output coverage before creating the sanctum. Both First Breath prompts route any initializer failure to a stop.
- Executable tests render the shipped template using the builder's processor and run the resulting initializer. They cover memory preservation, idempotency without seed assets, autonomous Pulse, missing seed input or declaration, and identical IDE mirrors.
- Existing files must also decode as UTF-8, matching the waking reader. Fresh scaffolding exclusively creates the sanctum directory, so an initializer that loses a race exits without adopting the other initializer's files. Regressions cover invalid memory bytes and an injected creation race.

## Review Triage Log

- Medium, deferred — wake has always taken a distinct two-file activation route. This item fixes initializer success and preserves the existing activation protocol.
- High, patched — validate required files as UTF-8 before reporting an existing sanctum complete. The test verifies the invalid original bytes are preserved.
- Medium, deferred — fresh initialization already creates its final directory before completing the copy. A rollback-free transactional publication change is separate from rejecting an incomplete existing sanctum.
- High, patched — claim the fresh directory exclusively and fail with a retry message if another initializer has already created it. The collision test verifies that the other initializer's memory is not changed.
- Medium, deferred — the generated initializer receives optional Pulse through its configured template list. A missing autonomous flag or declaration is a generator contract problem, not an accepted partial configured output.
