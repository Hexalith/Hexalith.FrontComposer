---
title: "DW-1353 schema delta member details"
type: bugfix
ticket: ""
created: "2026-12-08"
status: built
baseline_revision: "498faf07ff76dbda2729a08d443d770d440d05a2"
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem:** A schema delta identifies that a field's enum members or validation constraints changed but does not tell maintainers which member or constraint changed.

**Approach:** Expose bounded, ordinally ordered names through the existing optional delta parameters. Identify enum additions and removals and changed validation keys without disclosing constraint values. Preserve one delta per field and kind, paths, message keys, classifications, fingerprints and MCP response fields.

</frozen-after-approval>

## Implementation Notes

The oneshot change is confined to the Schema analyzer, its internal read-only
parameter map, and its direct fixture.
MCP consumes only the returned aggregate decision, not the delta parameters.
The analyzer compares ordinally sorted member sequences without losing duplicate
enum occurrences. The output shows up to four safe labels of up to 64 UTF-16
code units per change kind. A separate count records labels omitted for safety
or length. Labels need a visible base character. Validation values participate
in the comparison but never enter the diagnostic. Analyzer-generated parameter
maps preserve ordinal value equality for repeatable comparisons without changing
public `SchemaDelta` equality behavior for maps supplied by API callers.

## Plan Change Log

## Review Triage Log

- Medium, patched. Independently generated maps originally compared by reference,
  making otherwise identical deltas unequal. The analyzer-owned map now compares
  immutable key/value snapshots ordinally and supplies a matching hash code.
- Low, patched. Combining-only and default-ignorable Hangul labels had no visible
  base. Such labels are counted as omitted, without dropping international or
  supplementary-plane characters from visible names.
- Low, patched. Tests now cover independent equality, the inclusive 64-code-unit
  boundary, omitted removals, and an all-omitted change. Test documentation identifies
  the observable behavior of each regression.

## Verification

- `dotnet build src/Hexalith.FrontComposer.Schema/Hexalith.FrontComposer.Schema.csproj --configuration Release --no-restore` — `net11.0` and `netstandard2.0` passed, 0 warnings and 0 errors.
- `DiffEngine_Disabled=true dotnet test tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --filter-class "*SchemaMigrationDelta*" --results-directory "$TMPDIR/results" --no-artifact-post-processing` under `run-with-temp` — 94 passed, 0 failed, 0 skipped.
- `git diff --check` for the item paths passed.
- The staged-candidate CA1707 inventory comparison against `c2ff68a528596aa92c99dcb1b644070511cfa52b` reproduced both prior seals and recorded only the four planned test methods (3787 to 3791, no Contracts change).
- The Shell xUnit runner's `AnalyzerPolicy_IdentifierInventory_MatchesSeal` passed (1/1) in a disposable checkout of the staged candidate.
