---
title: 'DW-1393 Reject obsolete compatibility baseline prose'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The live schema 2.0 compatibility suppression ledger no longer uses `baselinePolicy`, but both the release policy and diagnostic governance silently accept it. This lets free-form prose re-enter the ledger even though it has no effect on the published baseline.

**Approach:** Reject the obsolete member in both live ledger validators with a diagnostic that omits its contents. Leave the schema version, existing suppression rows and historical documents unchanged. Remove the obsolete member from valid fixtures and prove that its presence is rejected.

</frozen-after-approval>

## Implementation Notes

- The schema check takes precedence. Immediately afterward, the canonical Python release policy and C# diagnostic governance reject the presence of the obsolete top-level member regardless of its JSON value and report no member contents. The checked-in ledger and its baseline, suppression rows, and version are unchanged.
- Removed the obsolete member from two otherwise valid C# fixtures. The focused Python and C# controls accept the same ledger without the member and reject it with either a string or JSON null. Both Python controls failed against the original validator because it raised no error.
- `run-with-temp python3 -m unittest tests.eng.test_pack_release_packages -q` passed 63 tests.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj -c Debug -m:1` passed with no warnings or errors. The resulting Debug assembly passed all 14 cases with `-method '*DiagnosticRegistryTests.CompatibilitySuppression*'`.

- Review follow-through redacts duplicate JSON member names, with a raw JSON control that places a duplicate inside the obsolete member. Both validators now also exercise an empty value and verify that an unsupported version wins over a well-formed obsolete member.
- The final Python pack-policy lane passed all 65 tests. A repeat of the Debug project-reference build encountered CS7036 errors in concurrent Shell lifecycle edits unrelated to this change. Rebuilding the test project against the previously successful Debug dependencies with `--no-restore -p:BuildProjectReferences=false` succeeded with no warnings or errors, and all 16 focused compatibility cases passed.

## Review Triage Log

- Medium, patched: Duplicate JSON detection still fails closed without disclosing keys nested inside obsolete input.
- Low, patched: Both validators explicitly reject an empty value.
- Low, patched: Both negative controls verify unsupported schema takes precedence over obsolete-member validation for valid JSON.
