---
title: 'Harden owner-tree MSBuild scanning for no_minver check (DW-1722)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '107d38a6f5206f4f6b74d00f15b4c795b47a5544'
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

**Problem:** The `no_minver` owner check in `eng/dependency_graph.py` originally inspected only `Directory.Build.props`. Follow-up commits (`0f5fef9a` and `b75bcdf5`) extended scanning to tracked `.csproj`, `.props`, and `.targets` files and percent-escaped package IDs, but left remaining gaps: `Update` attributes and case-variant `Include`/`Update` attribute names were unchecked, legacy `http://schemas.microsoft.com/developer/msbuild/2003` XML namespaces declared on nested elements were missed while arbitrary foreign root namespaces were stripped, root `MinVer*` configuration property checks were case-sensitive, non-regular symlink blobs (`120000`) could bypass regular-blob enforcement, `_tree_entry` used non-`-z` `ls-tree` output without `--literal-pathspecs`, policy documentation in `eng/dependency-governance.md` did not describe the `no_minver` owner-tree contract, and regression tests did not cover `Update`, nested/prefixed namespaces, malformed XML, symlinks, or submodule gitlink exclusion.

**Approach:** Harden `assert_no_minver`, `read_blob`, `_tree_entry`, and `assert_no_minver_in_tracked_files` in `eng/dependency_graph.py` to scan all regular owner-committed `.csproj`, `.props`, and `.targets` blobs (strictly excluding submodule gitlinks, preserving the fail-closed check when root `Directory.Build.props` is absent), check both `Include` and `Update` attributes case-insensitively on `PackageReference`/`GlobalPackageReference`, handle unnamespaced and legacy MSBuild 2003 XML namespaces per element without stripping foreign namespaces, enforce case-insensitive `MinVer*` configuration checks on root `Directory.Build.props`, fail closed on symlinks/non-regular blobs and malformed XML, document the scope in `eng/dependency-governance.md`, and add comprehensive unit and negative-control tests in `tests/eng/test_dependency_graph.py`.

</frozen-after-approval>

## Implementation Notes

- Hardened `eng/dependency_graph.py`:
  - Added `_MSBUILD_2003_NAMESPACE` and `_msbuild_local_name(tag)` so `assert_no_minver` recognizes unnamespaced elements and legacy `http://schemas.microsoft.com/developer/msbuild/2003` elements (whether declared on `<Project>`, declared on nested elements such as `<ItemGroup>`, or explicitly prefixed), while ignoring unrelated foreign XML namespaces (e.g., vendor metadata under `<ProjectExtensions>`) and non-string XML nodes.
  - Updated `assert_no_minver` to inspect both `Include` and `Update` attributes case-insensitively on `PackageReference` and `GlobalPackageReference` (preserving `_includes_minver` semicolon-splitting, case-insensitive matching, and percent-escape rules, while continuing to allow `Remove="MinVer"`), and made root `Directory.Build.props` `MinVer*` configuration checks case-insensitive (`lower_name.startswith("minver")`).
  - Added `require_regular_blob: bool = False` to `read_blob` and enabled it in `assert_no_minver_in_tracked_files` so symlink (`120000`) or other non-regular entries in tracked `.csproj`/`.props`/`.targets` paths fail closed with `must be a regular committed blob`.
  - Updated `_tree_entry` to use `git --literal-pathspecs ls-tree -z` so exact-path lookups handle non-ASCII and bracketed filenames cleanly without C-quoting or pathspec globbing, while preserving strict `entry_path == path` matching.
- Documented the owner-tree `no_minver` contract in `eng/dependency-governance.md` (`## Owner-tree no_minver check scope`).
- Added 4 comprehensive test methods (with subtests) in `tests/eng/test_dependency_graph.py`:
  - `test_no_minver_rejects_update_attribute_namespaces_and_case_variants`
  - `test_no_minver_rejects_root_and_nested_update_and_config_at_selected_commit`
  - `test_no_minver_malformed_xml_and_symlink_fail_closed`
  - `test_no_minver_excludes_submodule_gitlinks_and_passes_clean_owner_tree`
- Updated DW-1722 in `_bmad-output/initiative-frontcomposer/deferred-work.md` to `status: done 2026-12-12`.

## Plan Change Log

- None.

## Review Triage Log

- Self-review caught two refinements and applied both before final verification:
  1. Eliminated duplicate `_tree_entry` git subprocess calls per scanned MSBuild file by moving regular-blob mode validation (`mode in {"100644", "100755"}`) into `read_blob(..., require_regular_blob=True)` instead of invoking `_tree_entry` separately before `read_blob`.
  2. Added `--literal-pathspecs` and `-z` to `_tree_entry` so paths containing non-ASCII characters or literal brackets are resolved deterministically without git C-quoting or pathspec globbing, and extended the submodule exclusion test to also materialize a `MinVer`-referencing `.csproj` on disk under the submodule path to prove working-tree isolation alongside gitlink exclusion.

## Verification

- `python3 -m py_compile eng/dependency_graph.py tests/eng/test_dependency_graph.py`: passed (`0` errors).
- `python3 -m unittest tests/eng/test_dependency_graph.py -v`: passed `225/225` tests (`0` failures, `2` skipped — all 8 `no_minver` test methods passed).
- `python3 eng/dependency_graph.py --root . validate --commit "$(git rev-parse HEAD)"`: passed (`"ok": true`, `edge_count: 76`, `selectors_validated: 9`).
- `git diff --check` and zero UTF-8 BOM check across all modified/created files: passed cleanly.
