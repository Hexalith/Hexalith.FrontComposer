---
title: 'Scope mutation nightly restores to exact job projects (DW-1744)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '6fe4ecf241aaa1d7524ec838e4e8aa132e31c177'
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

**Problem:** `.github/workflows/mutation-property-nightly.yml` still runs full-umbrella `dotnet restore Hexalith.FrontComposer.slnx` in all three jobs (`source-tools-mutation-segment`, `source-tools-mutation`, and `lifecycle-properties`) even though Stryker mutation configs were already narrowed to project-scoped Release builds (`spec-actions-30978026706-fix-source-tools-mutation.md`) and `lifecycle-properties` only tests `Hexalith.FrontComposer.Shell.Tests.csproj` in Release mode (and previously omitted `-p:Configuration=Release` on its solution restore, triggering Debug/local-submodule restore mode via `Directory.Build.props`).

**Approach:** Replace every `dotnet restore Hexalith.FrontComposer.slnx` in `.github/workflows/mutation-property-nightly.yml` with exact project-scoped Release `dotnet restore <csproj> -p:Configuration=Release` invocations covering each job's built, mutated, and tested project graph, and add pure-stdlib structural YAML regression tests (with negative controls) in `tests/eng/test_mutation_artifact_publication.py` (which executes in blocking Gate 2b).

</frozen-after-approval>

## Implementation Notes

- Audited all workflows under `.github/workflows/` (`mutation-property-nightly.yml`, `nightly.yml`, `quarantine-governance-nightly.yml`) and confirmed:
  - `nightly.yml` is already project-scoped (`Hexalith.FrontComposer.Shell.Tests.Bench.csproj`) with no solution restore.
  - `quarantine-governance-nightly.yml` intentionally builds and tests the full solution for `Category=Quarantined`.
  - `.github/workflows/mutation-property-nightly.yml` had three remaining full-umbrella `dotnet restore Hexalith.FrontComposer.slnx` sites across all three jobs.
- Audited every job's built, mutated, and tested `.csproj` graph across `.github/workflows/mutation-property-nightly.yml`, `eng/stryker_compat.py`, `.github/happy-sharding/happy_sharding.py`, `tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-{happy-path,error-handling}.json`, and `eng/run-lifecycle-property-suite.ps1`:
  - `source-tools-mutation-segment`: builds `tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj` (`Release --no-restore`) and runs Stryker against `src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj` + `tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj`. Restoring `tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj -p:Configuration=Release` transitively restores `Hexalith.FrontComposer.SourceTools.csproj` and its full Release `<ProjectReference>` closure (`Contracts`, `Contracts.UI`, `Schema`, `Mcp`, `Shell`, plus `TestNamingSuppressor` via `tests/Directory.Build.props`) without touching submodule UI projects; `eng/stryker_compat.py prepare` restores/builds its private Stryker tool in an isolated scratch directory.
  - `source-tools-mutation`: mirrors the exact `source-tools-mutation-segment` preparation environment and builds `tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj` (`Release --no-restore`); updated to the same project-scoped Release restore while preserving `dotnet tool restore`.
  - `lifecycle-properties`: invokes `./eng/run-lifecycle-property-suite.ps1`, which runs `dotnet test tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release ...`; replaced `dotnet restore Hexalith.FrontComposer.slnx` (which previously omitted `-p:Configuration=Release` and defaulted to Debug/local-submodule mode in `Directory.Build.props`) with `dotnet restore tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -p:Configuration=Release`.
- Verified via `git grep` across `tests/` (including `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs`) that no C# or Python governance test pins `dotnet restore Hexalith.FrontComposer.slnx` in `mutation-property-nightly.yml`.
- Added pure-stdlib structural YAML parser/auditor (`_parse_workflow_jobs`, `_split_shell_commands`, `_project_reference_closure`, `audit_mutation_nightly_restores`) and `MutationNightlyProjectScopedRestoreTests` in `tests/eng/test_mutation_artifact_publication.py` verifying:
  - No job in `.github/workflows/mutation-property-nightly.yml` runs a solution-wide (`*.slnx`/`*.sln`) or bare `dotnet restore`.
  - Every job's project-scoped `dotnet restore` passes `-p:Configuration=Release`, references an existing regular `.csproj` inside the repo, and transitively covers (prior in step order) every `.csproj` built with `dotnet build`, tested with `dotnet test`, targeted/tested by Stryker (`stryker_compat.py run`, `happy_sharding.py capture`), or tested via invoked `.ps1` scripts (`eng/run-lifecycle-property-suite.ps1`).
  - Comments mentioning `dotnet restore Hexalith.FrontComposer.slnx` and `dotnet tool restore` do not false-positive.
  - Nine negative-control subtests confirm fail-closed rejection of solution-wide restore, bare restore, missing `-p:Configuration=Release`, missing project restore, unrelated project restore failing Stryker or lifecycle-property coverage, nonexistent `.csproj`, absolute path restore, and misordered restore after `--no-restore` build.

## Plan Change Log

- None.

## Review Triage Log

- Self-review caught and fixed five edge cases before final verification:
  1. `_dotnet_positional_args` previously skipped every `/`-prefixed token as an MSBuild switch, which could mask an absolute Linux path like `/tmp/Foo.csproj`; restricted slash-switch skipping to single-segment `/[A-Za-z?][^/]*` switches not ending in `.csproj`/`.slnx`/`.sln` and added an `absolute-path-restore` negative control.
  2. `_strip_yaml_inline_comment` now handles YAML `''` escaped single quotes inside single-quoted scalars.
  3. Resolved `.py` script invocations (`stryker_compat.py`, `happy_sharding.py`) relative to step `working-directory` via `_resolve_repo_relative` instead of suffix-only matching.
  4. Added fail-closed rejection of bare `dotnet build`/`dotnet test` without an explicit `.csproj` target and recognized path-qualified `.../dotnet` invocations.
  5. Normalized the `restore-after-no-restore-build` negative-control replacement string to `\n` to match Python `Path.read_text()` universal-newline output.

## Verification

- `python3 -m unittest tests/eng/test_mutation_artifact_publication.py tests/eng/test_mutation_triage.py tests/eng/test_stryker_compat.py tests/eng/test_trace_mutation_run.py -v`:
  - `tests/eng/test_mutation_artifact_publication.py`: `20/20` passed (`0` failures, `0` skips), including all 3 new `MutationNightlyProjectScopedRestoreTests` methods (and 9 negative-control subtests).
  - `tests/eng/test_stryker_compat.py`: `28/28` passed (`0` failures, `0` skips).
  - `tests/eng/test_trace_mutation_run.py`: `9/9` passed (`0` failures, `0` skips).
  - `tests/eng/test_mutation_triage.py`: `26/26` passed in `MutationInventoryTests` and `SuccessorLedgerTests`, plus `FiniteTriageTests.testAggregateRequiresMatcherAfterStrictBothAndGuardScansItsAudit` passed directly against the modified workflow (`PASS`); `FiniteTriageTests.setUpClass` hit a pre-existing unrelated local-environment error from an untracked/gitignored workspace directory `artifacts/mutation/replay-3297cbdc-20261128T084753Z/skill-collection-controls/verification.json` whose `sourceCommit` predates `ce16747a`.
- `python3 -m unittest tests/eng/test_stryker_compat.py tests/eng/test_trace_mutation_run.py -v`: `37/37` passed (`0` failures, `0` skips).
- `git diff --check` and UTF-8 BOM check across all modified/created files: passed cleanly (zero BOMs, preserved CRLF in `.github/workflows/mutation-property-nightly.yml`, `tests/eng/test_mutation_artifact_publication.py`, and `_bmad-output/initiative-frontcomposer/deferred-work.md`).
