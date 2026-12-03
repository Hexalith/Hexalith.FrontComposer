---
title: Align nested grid and command target identities
type: bugfix
created: '2026-12-03'
status: done
route: oneshot
review_loop_iteration: 0
baseline_commit: 7d56eb80dc786b2dd75cde77b828a2a956e495db
context: []
---

<frozen-after-approval reason="DW-1830 and the approved command-target contract">

## Intent

The command generator currently checks a C# source name and may inherit an enclosing
bounded context, so a valid nested grid key cannot identify that projection's command target.
Use the grid's existing canonical key in both command target modes. Keep the CLR projection
type in the target snapshot and reject noncanonical fixed view keys.

</frozen-after-approval>

## Implementation Notes

- Reuse the nested CLR-name construction and resolve only the projection's own bounded context
  when forming the command's canonical key. Keep enclosing bounded contexts for command parsing.
- Compile generated forms and grids for nested keywords, explicit and default contexts, and
  both target modes. Assert that an obsolete dotted C# key fails closed.
- Document the canonical nested name in the DataGrid reference.
- Refresh only the three edited source fingerprints and 96 dependent current mutation identity
  hashes. All reviewed spans, native IDs, allowances, crosswalk and evidence receipts are unchanged.

## Review Triage Log

- Fixed: a configured bounded context may contain a colon. Nested grids now emit the model's
  CLR projection type directly for row snapshots and reconciliation instead of interpreting the
  view key. A compiled regression exercises the generated row snapshot with a colon context,
  a keyword identifier, explicit/default prefixes and a stale dotted key.
- Existing top-level grid output and historical mutation receipts remain unchanged. The source
  seals verify literal span/allowance preservation, not a new native mutation run.

- Fixed: the regression now invokes the generated row-identity helper and verifies the result, and is included in the error-handling mutation selector.
- Existing provider/dispatch contract guards cover invalid provider responses. The new provider case pins the canonical expected view key in the generated guard without duplicating those controls.
- Kept context lookup per parser to preserve enclosing-context rules for commands. Both grid and target use the same nested CLR naming helper.
- Documented keyword escaping and the empty context prefix for global-namespace projections.

## Verification

- SourceTools.Tests Debug build succeeded with zero warnings and errors.
- The nested projection, generator driver, and command parser classes passed all 114 tests.
- The mutation validator accepted all 836 exact identities. The CA1707 identifier tool returned
  all four existing seal values with the new test file present in a temporary Git index.
- All 49 finite mutation validation tests passed.
