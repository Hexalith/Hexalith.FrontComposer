---
title: 'DW-954 Anchor formatting warnings from inherited metadata'
type: bugfix
ticket: ''
created: '2026-12-15'
status: built
baseline_revision: 'a0b21bc91b7b6192b875c2fc9675976b3388a276'
route: full
route_source: pinned
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [CONTRIBUTING.md, .editorconfig, .gitattributes, Directory.Build.props, references/Hexalith.AI.Tools/hexalith-llm-instructions.md]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Commands can inherit public properties from referenced assemblies. When an inherited property has an invalid formatting annotation, HFC1032 currently points to the first character in the consumer file because a metadata property has no source span. Anchor that warning at the declaration of the command being generated. Success is an emitted HFC1032 whose source location is the derived command declaration for a PE-reference fixture.

## Boundaries & Constraints

**Always.** Retain the source property location when present, including when the base type is in another source file. Preserve diagnostic ID, messages, severity, order, and default formatting.

## I/O & Edge-Case Matrix

| Scenario | Input | Expected behavior |
| --- | --- | --- |
| Referenced base type | A source command inherits a PE metadata property with invalid currency formatting | HFC1032 points to the source command declaration. |
| Base type in source | A source command inherits the same property from a separate source file | HFC1032 points to the original property declaration. |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.SourceTools/Parsing/AttributeParser.cs` carries display-format input through `ParseProperty` and emits HFC1032 in `EmitLevel1FormatDiagnostic`. Compute the source anchor once and keep it consistent across conflict, type, and window warnings.
- `src/Hexalith.FrontComposer.SourceTools/Parsing/CommandParser.cs` already has the source command target path and position. Its inherited-setter diagnostic uses that location when a property lacks source.
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Parsing/CommandParserTests.cs` includes a metadata-base fixture that emits a PE and checks consumer diagnostic positions. `Level1FormatAnnotationParserTests` checks existing format semantics.
- `_bmad-output/initiative-frontcomposer/plan-dw-955-report-conflicting-format-errors.md` records how the finite mutation validator tracks parser spans. Preserve prior reviewed dispositions and validate changed source against the current finite identity tooling.

## Tasks & Acceptance

- [x] Pass the existing target fallback anchor into the shared format parser for source-declared commands and projections.
- [x] Use property source coordinates when they exist. Use the source target fallback for metadata-backed annotations.
- [x] Prove the metadata case with a compiled reference and cover an inherited source property from a separate file.

## Implementation Notes

The parent handles ledger status, CA1707 test identifiers, and the scoped commit. Keep Git and other tracked changes untouched. Use `run-with-temp` for focused builds and tests. The parent completed the baseline Aspire resource check in an isolated checkout. The baseline Builds gitlink is `acefd8f54695ad722e0a339881a90906c9dc173d`. For validation only, use exact pinned submodules in a disposable copy if needed. Preserve concurrent edits outside this item.

Read `eng/check-mutation-triage.py` and the DW-955 mutation mapping precedent. Existing reviewed expressions `propertySymbol.Locations.FirstOrDefault`, `location.SourceTree?.FilePath ?? fallbackFilePath`, and the line break string literal can remain unchanged. Preserve existing source expression identities and dispositions. If exact native mutation is unavailable, state what the finite validator proves and where the remaining evidence gap is.

## Plan Change Log

- The format writer uses the same target fallback for every warning and resolves the property location at each call. Keeping location resolution in the writer preserves the exact reviewed mutation spans without adding mutable state.

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | The new public test identity changes the CA1707 inventory. The parent stages the isolated patch and refreshes the exact declarations. |
| Low | Patch | The isolated Release build and all 92 parser and format tests passed. The baseline reproduces the PE warning at `(0,0)`. The clean finite check admitted all 851 identities, including unchanged reviewed spans and dispositions across both modified parsers. Matching native mutation reports were unavailable for both cohorts. |
| Low | Patch | The HFC1032 help page now covers inherited annotations from compiled assemblies and tells command authors where to find the property. |
| Low | Patch | The new theory and its branches use the project's Allman braces. |

## Verification

- Build `tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj` in Release. Run `CommandParserTests` and `Level1FormatAnnotationParserTests` with the built xUnit executable and `DiffEngine_Disabled=true`.
- Run the finite mutation catalog validator against the final source and check the C# test identifier inventory if declarations changed.
