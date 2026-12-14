---
title: 'DW-955 Report invalid formats alongside annotation conflicts'
type: bugfix
created: '2026-12-14'
status: built
baseline_revision: 'e4032a45fefe381cd90bd9dc38ac2c5443d1b27a'
route: full
route_source: pinned
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - AGENTS.md
  - CONTRIBUTING.md
  - _bmad-output/project-docs/architecture.md
  - references/Hexalith.AI.Tools/hexalith-llm-instructions.md
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem.** When two mutually exclusive Level 1 format annotations are present, HFC1032 reports only the conflict. An author has to compile again to find annotations that are individually incompatible with the field.

**Approach.** Retain the conflict as the first warning and report each type-incompatible annotation in that same compilation. Keep generated default formatting whenever a conflict exists.

## Boundaries & Constraints

**Always.** Preserve the HFC1032 ID, severity, property anchor, and existing single-annotation behavior. A conflict shall never select a formatter. Preserve existing validation of relative-time window arguments and their fallbacks.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Parsing/AttributeParser.cs` contains `ParseDisplayFormat`, the shared diagnostic writer, and type-support rules. Reuse them without copying diagnostic messages.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Parsing/Level1FormatAnnotationParserTests.cs` exercises single annotations and conflict ordering.
- `docs/diagnostics/HFC1032.md` describes the warning and should reflect the new behavior if its existing description needs an update.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.SourceTools/Parsing/AttributeParser.cs` collect type errors after reporting a conflict without changing default formatting.
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Parsing/Level1FormatAnnotationParserTests.cs` cover fields incompatible with both annotations and fields compatible with one, including stable warning order and fallback.

## Implementation Notes

Use a private disposable build output under `run-with-temp`. Keep edits to named files. The parent owns the shared ledger, Git index, commit, and final identifier reseal if required.

Release SourceTools build passed with zero warnings and errors. The four focused classes passed all 47 cases. The finite metadata validator accepted the exact existing 851 reviewed spans and admissions. The two mutation metadata files reseal the AttributeParser source and identity digests.

The final conflict-only unsupported-type guard passed all 28 focused tests. The metadata validator admitted 851 reviewed identities and all 103 AttributeParser spans and dispositions were preserved. The refreshed Release build passed.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | An unsupported global-namespace type can have the same display name as a supported type. The parser must treat that type as incompatible when reporting the conflict. |
| Medium | Patch | The renamed method is a tracked public test identifier. This commit reseals its test-scope inventory. |

## Verification

Build the SourceTools test project in Release and run `Level1FormatAnnotationParserTests` with `DiffEngine_Disabled=true`.
