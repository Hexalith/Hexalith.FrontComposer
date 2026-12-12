---
title: 'Distinguish catalog property/package cardinality and Choose diagnostics and handle namespaced catalogs (DW-1718)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: 'e0cef205449c068d1a55005840a8acf82bd99daf'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** DW-1718 remained open in `_bmad-output/initiative-frontcomposer/deferred-work.md` after foundational commits `f5528590` and `feeb290e` (`Refs: DW-1718`) added `_require_unique_catalog_property` and Expat-based `_parse_selected_catalog_xml` MSBuild namespace normalization. Auditing the current implementation against the DW-1718 requirements revealed two remaining diagnostic defects and coverage gaps: (1) mutually exclusive `<Choose>/<When>/<Otherwise>` declarations (2+ branches) hit the cardinality check before `Choose`-branch detection in `assert_selected_catalog_property`, `assert_selected_catalog_property_shape`, and `assert_authoritative_package_presence`, misreporting multi-branch `Choose` blocks as plain duplicate declarations; and (2) in `assert_authoritative_package_presence`, the ancestor `Condition` check ran before the `Choose` check, so any `<PackageVersion>` inside `<Choose><When Condition="...">` reported `must be unconditional` instead of `Choose branch`.

**Approach:** Add a shared `_reject_choose_selected` helper in `eng/dependency_graph.py` that rejects property or package declarations selected solely through MSBuild `<Choose>/<When>/<Otherwise>` branches before cardinality and ancestor-condition checks (while preserving duplicate-declaration diagnostics when a top-level declaration is mixed with a `<Choose>` declaration), expand unit and negative-control tests in `tests/eng/test_dependency_graph.py` covering conflicting duplicates, mutually exclusive `Choose` branches for properties and packages, legacy-namespaced drifted values/Choose branches, and foreign root namespaces, and close DW-1718 in `_bmad-output/initiative-frontcomposer/deferred-work.md`.

</frozen-after-approval>

## Implementation Notes

- Audited commits `f5528590` and `feeb290e` (`Refs: DW-1718`) against current `eng/dependency_graph.py`:
  - `_parse_selected_catalog_xml` (Expat with `namespace_prefixes=True`) already normalizes the legacy MSBuild default namespace `http://schemas.microsoft.com/developer/msbuild/2003` across required properties and required packages, strips one top-level opaque `<ProjectExtensions>`, and fails closed on foreign root namespaces, prefixed roots, or mixed/nested namespaces rather than misreporting missing properties/packages.
  - `_require_unique_catalog_property` already separates missing declarations (`found no declarations`) and duplicate declarations (`found N declarations with values [...]`) from single-declaration value drift (`expected 'X', found 'Y'`).
- Added `_reject_choose_selected(elements, subject, parents, context)` in `eng/dependency_graph.py` and invoked it prior to cardinality checks in:
  - `assert_selected_catalog_property` (also reusing the computed `_parent_map(root)` instead of traversing twice),
  - `assert_selected_catalog_property_shape` (after removing any proven inactive qualification override, removing the now-redundant single-element `Choose` check), and
  - `assert_authoritative_package_presence` (fixing the unreachable `Choose branch` diagnostic for `<Choose><When Condition="...">` where the ancestor `Condition` check previously fired first).
- Preserved exact fail-closed behavior for mixed top-level + `<Choose>` declarations (such as `test_frontcomposer_profile_rejects_scoped_or_duplicate_qualification`) by requiring `elements and all(...)` in `_reject_choose_selected`.
- Added 5 new test methods (plus a stronger non-value-drift assertion in `test_required_property_duplicate_fails_with_actionable_diagnostic`) in `tests/eng/test_dependency_graph.py`:
  - `test_required_property_conflicting_duplicate_reports_cardinality_not_value_drift`
  - `test_required_property_mutually_exclusive_choose_branches_report_choose_branch`
  - `test_required_package_choose_and_cardinality_diagnostics_are_distinct_from_value_drift`
  - `test_namespaced_catalog_reports_actual_drift_and_rejects_foreign_root_namespace`
  - `test_foreign_root_namespace_fails_at_catalog_parse_not_missing_property_or_package`
- Marked DW-1718 `status: done 2026-12-12` with evidence-backed resolution notes in `_bmad-output/initiative-frontcomposer/deferred-work.md`.

## Plan Change Log

- None.

## Review Triage Log

- Self-review checked four edge cases before final verification:
  1. Confirmed `if elements and all(...)` in `_reject_choose_selected` prevents empty lists (`all([]) is True`) from misreporting missing properties/packages as `Choose` branches and prevents mixed top-level + `<Choose>` duplicates from breaking `test_frontcomposer_profile_rejects_scoped_or_duplicate_qualification`.
  2. Verified `assert_authoritative_package_presence` still reports `must be unconditional in the shared catalog` for non-`Choose` conditional `<PackageVersion Condition="true" .../>` rows (added explicit negative-control assertion).
  3. Verified `assert_guarded_imports` retains its own `Choose` check via `_assert_static_property_conditions`.
  4. Verified foreign root namespaces (`<Project xmlns="urn:unexpected-msbuild-namespace">`) fail end-to-end in `evaluate_semantics` at catalog parse time (`unprefixed MSBuild Project root`) and never report `found no declarations` or `found 0` (added dedicated end-to-end test `test_foreign_root_namespace_fails_at_catalog_parse_not_missing_property_or_package`).

## Verification

- `python3 -m unittest tests/eng/test_dependency_graph.py -v`: passed `219/219` active tests (`Ran 221 tests`, `0` failures, `2` pre-existing environment-conditional skips).
- `python3 eng/dependency_graph.py --root . validate --commit "$(git rev-parse HEAD)"`: passed (`"ok": true`, `selectors_validated: 9`).
- `git diff --check`, zero UTF-8 BOM verification across all modified/created files, and pinned `commitlint` validation on the candidate commit message: all passed cleanly.
