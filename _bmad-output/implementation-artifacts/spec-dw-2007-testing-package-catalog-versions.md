---
title: 'DW-2007 Derive testing package expectations from the catalog'
type: 'refactor'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Testing package boundary checks duplicate centrally managed dependency versions. Those constants drift after a catalog update and can break the clean-consumer check even when the packages are correct.

**Approach:** Use the effective Release catalog to select the exact dependency versions for the detached consumer and its boundary assertions. Continue verifying packed dependency metadata, restored assets, and the mismatch diagnostic without changing the catalog or release gates.

</frozen-after-approval>

## Implementation Notes

- Evaluate the same Testing Release project used by `dotnet pack` with `-getItem:PackageVersion`, so MSBuild selects the effective standalone or umbrella catalog. Read only stdout as JSON and require one nonblank version for each of the seven test dependencies before packaging.
- Build the detached consumer's package references and exact restored-asset expectations from that catalog. Independently compare Components and Icons versions in applicable emitted nuspec dependencies. Existing package isolation, version-range equality, and Fluent v4 exclusions remain unchanged.
- Retain the mismatch theories with deterministic incorrect versions and assert that the diagnostic shows both the catalog version and the incorrect expectation. Existing test names and package pins are unchanged.
- Release build of the Testing test project succeeded with zero warnings or errors. All 197 native xUnit cases passed, including package and clean consumer checks. The two mismatch theories passed again with a disposable catalog override using distinct localization and test SDK versions. A separate disposable MSBuild evaluation verified independent Components and Icons selection with distinct pins.
- Keep exact comparisons for the catalog's canonical version strings. The fixture does not normalize version spellings or reinterpret ranges.
- Two persistent catalog fixtures exercise the same selectors and package reference builder as the detached consumer. One uses different Components and Icons pins. The other omits Icons `Version` metadata and expects a diagnostic naming the package and missing metadata.
- The reviewed Release test project rebuilt with zero warnings and errors, and all 199 native xUnit cases passed, including both new catalog checks and the detached package consumer.

## Review Triage Log

- Medium, patched — synthetic catalog selects distinct Components and Icons versions, and the same project-reference XML builder carries both into the consumer.
- Low, patched — missing Version metadata reports the specific missing package version.
- Low, not scoped — this test still verifies the exact central catalog version and emitted dependency range without adding a normalization dependency.
