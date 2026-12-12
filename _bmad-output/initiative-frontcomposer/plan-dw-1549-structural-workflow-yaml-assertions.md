---
title: 'Replace brittle CiGovernanceTests workflow YAML regexes with structural YAML parsing (DW-1549)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: 'ffb34f3623b3fcdb274ea301ef5936bfb74ab8d7'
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

**Problem:** `CiGovernanceTests` relied on brittle regex and string-slicing helpers (`ExtractOnBlock`, `ExtractJobPermissionsBlock`, `quality.IndexOf("\non:")`..`quality.IndexOf("\nconcurrency:")`, `quality.IndexOf("  browser-regressions-linux:")`..`quality.IndexOf("  epic9-live-acceptance:")`, and `^    strategy:` regexes) to assert GitHub Actions workflow trigger, job, strategy, and permissions invariants. Legal YAML reformatting (flow-style `on: { ... }`, `on: [push, pull_request]`, reordered top-level keys, quoted keys, varying indentation, or inline comments) caused false failures, while flow-style disallowed triggers (`on: [workflow_dispatch, push]`) or inline flow path filters (`on: { push: { paths: [...] } }`) could slip past line-anchored substring/regex checks.

**Approach:** Introduce a deterministic, zero-dependency, pure-C# structural YAML parser and workflow DOM helper (`WorkflowYamlNodeKind`, `WorkflowYamlNode`, `WorkflowYamlParser`, `WorkflowYamlDocument`) under `tests/Hexalith.FrontComposer.Shell.Tests/Governance/`, migrate the brittle workflow trigger/job/strategy/permissions assertions in `CiGovernanceTests` to structural queries without weakening any governance check, and add comprehensive regression tests in `WorkflowYamlDocumentTests`.

</frozen-after-approval>

## Implementation Notes

- Added four single-type helper files under `tests/Hexalith.FrontComposer.Shell.Tests/Governance/` (zero new NuGet packages; one C# type per file):
  - `WorkflowYamlNodeKind.cs`: `Null`, `Scalar`, `Sequence`, `Mapping` enum.
  - `WorkflowYamlNode.cs`: immutable YAML DOM node preserving `IsPlainScalar` (distinguishing unquoted plain scalars from quoted/block scalars for fail-closed boolean checks) and recursive mapping-key search (`ContainsMappingKeyRecursive`).
  - `WorkflowYamlParser.cs`: pure-C# YAML 1.2 subset parser supporting block and flow mappings/sequences (single-line, multiline, nested, trailing commas, implicit null entries), single/double quoted strings with escapes and multiline folding, block scalars (`|`/`>` with `-`/`+` chomping and explicit indentation indicators), multiline plain scalars, GitHub Actions `${{ ... }}` expressions inside flow collections, comments, CRLF/LF normalization, UTF-8 BOM, document markers (`---`/`...`), and fail-closed duplicate-key / syntax-error rejection.
  - `WorkflowYamlDocument.cs`: GitHub Actions workflow facade providing `GetTriggerNames`, `HasTrigger`, `TryGetTriggerConfig`, `TriggerCoversBranch`, `HasOnMappingKey`, `TryGetJob`, `GetRequiredJob`, `GetJobSteps`, `FindNamedSteps`, `FindNamedStepsAcrossWorkflow`, `TryGetJobStrategy`, `TryGetJobPermissions`, and fail-closed `MayContinueOnError`.
- Replaced `ExtractOnBlock`, `ExtractJobPermissionsBlock`, and brittle trigger/job/strategy slicing assertions in `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs` across:
  - `CommitlintJob_BlocksPrTitlesAndCommitMessagesUsedBySemanticRelease`
  - `BuildAndTestJob_IsBlockingAndHasGovernanceTelemetryGate`
  - `StoryArtifactValidatorGate_IsBlockingAndExact`
  - `QualityWorkflow_RunsAllPinnedBrowsersOnLinux`
  - `QualityWorkflow_PinsAccessibilityVisualGate`
  - `NightlyBenchmarkWorkflow_UsesEmbeddedPromptContractAndReadOnlyEvidence`
  - `ReleaseWorkflow_PinsReleaseEvidenceAndPackageBoundary`
  - `ReleaseWorkflow_RequiresManualExactSourceCiBeforeProduction`
  - `ReleaseEvidenceWorkflow_IndependentlyVerifiesPublishedArtifacts`
  - `GovernanceAutomation_UsesTrustedWriteContextsAndStableMarkers`
  - `Workflow_DoesNotUsePathFiltersThatCanSkipFrameworkGovernance`
- Added `tests/Hexalith.FrontComposer.Shell.Tests/Governance/WorkflowYamlDocumentTests.cs` (`[Trait("Category", "Governance")]`, PascalCase test method names without underscores so the CA1707 identifier inventory seal stays unchanged at `3807` / `ad2f4f0d648173f17a5a5d9eaecb8204495e89e6ab3d0d316222197ae67ca8fc`) covering all 13 real `.github/workflows/*.yml` files, flow mappings/sequences, reordered top-level keys, quoted keys/comments/block-scalar heredocs, CRLF/BOM, nested flow strategies/jobs, negative fail-closed cases, and malformed/duplicate-key rejection.

## Plan Change Log

## Review Triage Log

- Self-review hardened four parser/query edge cases:
  1. `WorkflowYamlParser.ParsePlainScalarWithContinuations`: check for `#` comments before `MeasureBlockIndent` so tab-indented comments after plain scalars are skipped consistently with `SkipIgnorableLines`.
  2. `WorkflowYamlParser.ParseQuotedScalarFromFragment` and `ReadBalancedFlowText`: require leading horizontal whitespace before trailing `#` comments so `'quoted'#notcomment` and `{ push: {} }#notcomment` fail closed with `FormatException`.
  3. `WorkflowYamlParser.ReadBalancedFlowText`: only open single/double quoted strings when preceded by a flow token boundary (`start`, whitespace, `{`, `[`, `,`, `:`), allowing apostrophes inside plain flow scalars (`env: { NOTE: don't skip browsers }`).
  4. `WorkflowYamlDocument.TriggerCoversBranch`: reject negated branch exclusions inside `branches` (`branches: [main, '!main']`) fail-closed.
- Added dedicated regression test cases in `WorkflowYamlDocumentTests` covering all four findings.

## Verification

- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` (with all new/modified `.cs` files staged) confirmed CA1707 inventory seal unchanged (`3807` / `ad2f4f0d648173f17a5a5d9eaecb8204495e89e6ab3d0d316222197ae67ca8fc`, Contracts `90` / `f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2`).
- `DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-artifact-post-processing --filter-class '*WorkflowYamlDocumentTests' --filter-class '*CiGovernanceTests' --filter-class '*AnalyzerPolicyGovernanceTests' --filter-class '*WorkflowContinueOnErrorMatcherTests' --filter-not-trait "Category=GovernanceBuild"` passed 249/249 tests (0 failures, 0 skips).
- `bash eng/check-committed-files.sh --staged`, `git diff --cached --check`, and `npx --no -- commitlint --edit <tmp_file>` passed cleanly.
