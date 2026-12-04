---
created: "2026-07-16"
updated: "2026-08-08"
epic: 11
sourceDecision: "_bmad-output/contracts/analyzer-elevation-decision-2026-07-16.md"
parentDecisionStory: "11.19d"
dependsOn: 11.22
owner: "Architect + Framework Maintainer + Release Owner"
due: "2026-09-11"
status: "done"
storyType: "implementation-phase"
approvalGate: "separate-architecture-product-approval"
approvalStatus: "approved"
approvedBy: "Administrator"
approvedOn: "2026-08-08"
releaseGate: "v1.0"
type: "feature"
title: "Recommended analyzer repository activation"
ticket: 23
story_id: "11.23"
story_key: "11-23-recommended-analyzer-repository-activation"
v6_source: "_bmad-output/implementation-artifacts/11-23-recommended-analyzer-repository-activation.md"
---

# Story 11.23: Recommended Analyzer Repository Activation

Status: done.

Executable intent and completion evidence live in
`_bmad-output/initiative-frontcomposer/archive-v6/build-records/spec-11-23-recommended-analyzer-repository-activation.md`.

## Story

As an Architect, Framework Maintainer, and Release Owner,
I want the approved `AnalysisMode=Recommended` posture activated and governed repository-wide,
so that analyzer strictness becomes a durable v1.0 build invariant.

## Acceptance Criteria

1. Given Stories 11.20-11.22 are done and their current census contains zero actionable findings,
   when activation begins, then `AnalysisMode=Recommended` is declared in root
   `Directory.Build.props` without adding analyzer packages, changing `TreatWarningsAsErrors=true`,
   or introducing a global/category CA suppression.

2. Given netstandard2.0 compiler-host compatibility is explicit, when the property is evaluated across
   Contracts, Schema, and SourceTools, then their intended analyzer/TFM boundaries are preserved and
   documented; no net10-only analyzer dependency enters SourceTools or a netstandard2.0 target.

3. Given the benchmark project currently overrides warnings-as-errors, when the repository gate is
   finalized, then that exception is explicitly reconciled so the forced Release solution build emits
   zero warnings and zero errors rather than relying only on process exit success.

4. Given analyzer policy can regress through configuration drift, when Governance tests run, then they
   prove the central `Recommended` setting, built-in-analyzers-only rule, unchanged warnings-as-errors,
   absence of broad CA suppression, ledger/config parity, and forced candidate/current build parity.

5. Given activation can affect emitted and public surfaces, when validation runs, then default,
   Governance, Contract, package/PublicAPI, schema, generated-output, Verify, Pact, docs, and artifact
   lanes required by the changed surfaces pass with no unapproved baseline drift.

6. Given this is a v1.0 release gate, when Story 11.23 reaches review, then sprint/release status links
   the passing evidence, the Release Owner confirms the gate, and rollback requires a separately
   approved policy change that does not lower warnings-as-errors or hide diagnostics globally.

## Tasks / Subtasks

- [x] Verify Stories 11.20-11.22 are done and regenerate a zero-actionable-finding census.
- [x] Add `AnalysisMode=Recommended` to root `Directory.Build.props` with approved TFM boundaries.
- [x] Reconcile the benchmark warning-policy exception with the zero-warning Release gate.
- [x] Add durable analyzer-policy Governance tests.
- [x] Run the full forced Release, test, compatibility, docs, and artifact gates.
- [x] Record Release Owner evidence and update sprint/release traceability.

## Dev Notes

### Preconditions

Do not start implementation while any earlier phase is not done, any exception lacks the required
ledger fields, or a forced command-line Recommended build reports an actionable diagnostic.

### Rollback

An emergency rollback after activation is a separately approved build-policy change. It may revert the
root `Directory.Build.props` `AnalysisMode` declaration while remediation proceeds, but may not lower
`TreatWarningsAsErrors`, add a third-party analyzer, or add a blanket `NoWarn`/category suppression.

### Required validation

The final forced Release build must report exactly 0 warnings and 0 errors. Process exit code alone is
insufficient. Run the complete default lane with `DiffEngine_Disabled=true`, explicit Governance and
Contract lanes, package/public API/schema/generated-output compatibility, docs validation, and story
artifact validation.

## References

- `_bmad-output/contracts/analyzer-elevation-decision-2026-07-16.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-recommended-analyzer-policy-and-exception-ledger-plan.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-recommended-analyzer-product-and-generator-burn-down-plan.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-recommended-analyzer-test-and-sample-burn-down-plan.md`

## Dev Agent Record

### Agent Model Used

### Debug Log References

### Completion Notes List

- 2026-08-08: Forced Recommended census at the approved implementation baseline completed with
  0 warnings / 0 errors before root activation. The activated Release build also completed with
  0 warnings / 0 errors.
- Root `Directory.Build.props` now declares `AnalysisMode=Recommended` beside unchanged
  `TreatWarningsAsErrors=true`. Contracts and Schema dual-TFM legs and the netstandard2.0 SourceTools
  host retain their existing boundaries.
- The Bench `TreatWarningsAsErrors=false` exception was removed after its census and activated Release
  evidence were both clean. The ledger records it as a fixed, no-remaining-control disposition.
- Governance now requires central Recommended, forbids any false TWAE declaration, proves representative
  effective properties (including Schema/SourceTools), and compares activated vs forced Recommended
  Release warning/error summaries.
- `docs/how-to/test-generated-components.md` renamed the CA1707-violating snippet method and added a
  namespace so the identifier inventory seal remains coherent under Recommended naming analysis.
- Release Owner evidence and AnalysisMode-only rollback posture are recorded in the canonical ledger.
- Architecture/Product approval is recorded via the frozen bmad-build specification approved 2026-08-08.

### File List

- `Directory.Build.props`
- `tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj`
- `tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerPolicyGovernanceTests.cs`
- `docs/how-to/test-generated-components.md`
- `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json`
- `_bmad-output/contracts/analyzer-elevation-decision-2026-07-16.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/build-records/spec-11-23-recommended-analyzer-repository-activation.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-recommended-analyzer-repository-activation-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`

## Change Log

- 2026-08-08: Code-review patches — discrete Story 11.23 activation evidence errors, exact census/Release
  command seals, Schema/SourceTools effective-property probes, activated-vs-forced summary parity,
  AnalysisMode rollback comment, Bench fixed-disposition pointer, elevation-decision current posture
  refresh, and docs CA1707 snippet inventory note.
- 2026-08-08: Activated central Recommended analysis, removed the Bench warning-as-error exception,
  and recorded Release Owner evidence and the activated governance proof.
- 2026-08-07: Named root `Directory.Build.props` as the Phase 4 `AnalysisMode=Recommended` activation location (11.19d code-review patch).
- 2026-07-16: Materialized approved staged-activation Phase 4 from Story 11.19d.


## Migration provenance

[Original source at the migration checkpoint](https://github.com/Hexalith/Hexalith.FrontComposer/blob/26e62843352389622b9633a6a79d7fbfcb9ccbfd/_bmad-output/implementation-artifacts/11-23-recommended-analyzer-repository-activation.md).

**Traces:** R8, R10. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

**Status:** done. **Depends on:** 11.22. **Owner:** Architect + Framework Maintainer + Release Owner.
**Due:** 2026-09-11. **Approval gate:** separate Architecture/Product approval. **Release gate:** v1.0.

As an Architect, Framework Maintainer, and Release Owner,
I want the approved `AnalysisMode=Recommended` posture activated and governed repository-wide,
So that analyzer strictness becomes a durable v1.0 build invariant.

**Given** Stories 11.20-11.22 are done with zero actionable findings,
**When** activation begins,
**Then** `AnalysisMode=Recommended` is declared centrally without new analyzer packages, weaker TWAE, or broad CA suppression.

**Given** netstandard2.0 compiler-host compatibility is explicit,
**When** the property is evaluated across Contracts, Schema, and SourceTools,
**Then** their TFM/analyzer boundaries remain preserved and documented.

**Given** the benchmark project has a warning-policy exception,
**When** the repository gate is finalized,
**Then** it is reconciled and the forced Release solution build reports zero warnings and zero errors.

**Given** analyzer policy can regress,
**When** Governance runs,
**Then** it proves the central setting, built-in-only rule, unchanged TWAE, no broad suppression, ledger/config parity, and candidate/current build parity.

**Given** activation can affect emitted/public surfaces,
**When** validation runs,
**Then** all required default, Governance, Contract, package/PublicAPI, schema, generated-output, Verify, Pact, docs, and artifact lanes pass without unapproved drift.

**Given** this is a v1.0 release gate,
**When** the story reaches review,
**Then** Release Owner evidence is linked and rollback requires a separately approved policy change that cannot weaken TWAE or hide diagnostics globally.

## Prior builds

### spec-11-23-recommended-analyzer-repository-activation.md

[Unchanged archived record](../../../archive-v6/build-records/spec-11-23-recommended-analyzer-repository-activation.md)

> title: 'Story 11.23 Recommended analyzer repository activation'
> type: 'refactor'
> created: '2026-08-08'
> status: 'superseded'
> superseded_by: '_bmad-output/implementation-artifacts/11-23-recommended-analyzer-repository-activation.md'
> review_loop_iteration: 0
> baseline_commit: '490447e3be5142c3793019fa5491c19b8910f899'
> context:
>   - '{project-root}/_bmad-output/implementation-artifacts/11-23-recommended-analyzer-repository-activation.md'
>   - '{project-root}/_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json'
>
>
> <frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">
>
> ## Intent
>
> **Problem:** Stories 11.20–11.22 cleared Recommended debt to zero, but central `AnalysisMode` is still absent, so Recommended is only a CLI posture and cannot gate v1.0.
>
> **Approach:** Stamp a fresh zero-finding census, declare `AnalysisMode=Recommended` in root `Directory.Build.props`, reconcile the Bench TWAE exception with a true zero-warning Release gate, flip Governance to prove central Recommended, and record Release Owner evidence.
>
> ## Boundaries & Constraints
>
> **Always:** Spec approval is Story 11.23's Architecture/Product approval. Keep root `TreatWarningsAsErrors=true` and built-in SDK analyzers only. Preserve Contracts/Schema multi-TFM and SourceTools `netstandard2.0`/Roslyn-host boundaries. Prefer removing Bench `TreatWarningsAsErrors=false` after Recommended Release shows 0W/0E including Bench; update ledger + Governance to match. Count MSBuild warning/error totals — exit code alone is insufficient. Record activation census, toolchain stamps, and AnalysisMode-only rollback posture.
>
> **Ask First:** Pre-activation census not zero; residuals when removing Bench TWAE=false; third-party analyzers; broad CA/`NoWarn` suppressions; API/schema/generated/Verify/Pact baseline changes; dependency/submodule bumps; lowering TWAE.
>
> **Never:** CLI-only or project-local activation instead of root props; analyzer packages; weaken TWAE; repo/category/project-wide CA suppressions; `obj/**` edits; mass-accept baselines; hide diagnostics; start while 11.20–11.22 are incomplete or ledger fields are missing.
>
> ## I/O & Edge-Case Matrix
>
> | Scenario | Input / State | Expected Output / Behavior | Error Handling |
> |----------|---------------|----------------------------|----------------|
> | Pre-activation census | Forced Recommended before props edit | Zero actionable findings; ledger stamp | Halt on any finding |
> | Central activation | Root `AnalysisMode=Recommended` | Owned TFMs evaluate Recommended; TWAE true | Halt if ns2.0/SourceTools breaks |
> | Bench reconciliation | Bench under Recommended Release | Solution 0W/0E; override removed or retained with updated disposition | Ask First on residuals |
> | Drift / rollback | Config drift or emergency revert | Governance fails closed; rollback may drop AnalysisMode only via separate approval | Never lower TWAE or blanket-suppress |
>
> </frozen-after-approval>
>
> ## Code Map
>
> - `Directory.Build.props` -- add `<AnalysisMode>Recommended</AnalysisMode>` beside `TreatWarningsAsErrors` (line 32).
> - `tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj` -- reconcile lines 8–11 TWAE=false with zero-warning Release.
> - `tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerPolicyGovernanceTests.cs` -- flip absence checks (~1415–1418, ~1555) to central Recommended; update Bench expectations (~1447–1454, ~1561–1569); keep built-in/TWAE/control seals; add activated build-parity proof.
> - `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` -- append 11.23 activation evidence; reconcile `benchmark-twae-exception` / `msbuild-benchmark-twae`; preserve 11.20–11.22 history.
> - `src/Hexalith.FrontComposer.{Contracts,Schema,SourceTools}/*.csproj`, `src/Directory.Build.props`, `.editorconfig` -- read-only TFM/host, doc-NoWarn, and CA1707/policy seals.
> - `_bmad-output/implementation-artifacts/11-23-recommended-analyzer-repository-activation.md`, `sprint-status.yaml`, `_bmad-output/contracts/analyzer-elevation-decision-2026-07-16.md` -- status/approval/v1.0 trail; refresh current-facing “no AnalysisMode” notes only.
>
> ## Tasks & Acceptance
>
> **Execution:**
> - [x] Forced Recommended census at implementation commit; append zero-finding stamp before editing root props.
> - [x] `Directory.Build.props` -- central `AnalysisMode=Recommended` beside unchanged TWAE=true.
> - [x] Bench csproj + ledger -- reconcile TWAE exception so forced Release reports 0W/0E.
> - [x] `AnalyzerPolicyGovernanceTests.cs` -- prove Recommended, built-in-only, TWAE, suppression bans, ledger parity, TFM boundaries, activated build parity.
> - [x] Run default (`DiffEngine_Disabled=true`), Governance, Contract, package/PublicAPI/schema/generated-output, docs, and story-artifact lanes for touched surfaces.
> - [x] Update story/sprint/Release Owner evidence; rollback remains AnalysisMode-only under separate approval.
>
> **Acceptance Criteria:**
> - Given 11.20–11.22 done and pre-activation census zero, when root props activate Recommended, then no analyzer packages, TWAE change, or global/category CA suppression is added.
> - Given Contracts/Schema/SourceTools boundaries, when properties evaluate, then TFM/host rules hold with no net10-only analyzer dependency on SourceTools or netstandard2.0.
> - Given Bench's former TWAE exception, when Release finalizes, then the forced solution summary shows 0W/0E.
> - Given Governance after activation, when checks run, then Recommended, built-in-only, TWAE, suppression bans, ledger parity, and build parity fail closed on drift.
> - Given touched surfaces, when validation runs, then lanes pass without unapproved baseline drift and sprint/release links v1.0 evidence.
>
> ## Spec Change Log
>
> - 2026-08-08: Code-review patches — discrete activation evidence errors; exact census/Release command seals; Schema/SourceTools property probes; activated-vs-forced warning/error summary parity; AnalysisMode rollback comment; Bench fixed-disposition pointer; elevation-decision current posture; docs CA1707 snippet note.
> - 2026-08-08: Activated the approved root `AnalysisMode=Recommended` posture after a fresh zero-finding
>   census; removed the clean Bench warning-as-error exception and recorded the activation evidence.
>
> ## Verification
>
> **Commands:**
> - Pre-activation census: `dotnet build Hexalith.FrontComposer.slnx -c Release --no-restore --no-incremental -m:1 -p:NuGetAudit=false -p:MinVerVersionOverride=4.0.0 -p:AnalysisMode=Recommended -p:TreatWarningsAsErrors=false` -- 0 findings.
> - Post-activation Release: same flags without AnalysisMode/TWAE overrides -- MSBuild `0 Warning(s)` / `0 Error(s)`.
> - `dotnet msbuild <Contracts|Schema|SourceTools|Bench> -p:Configuration=Release -getProperty:AnalysisMode,TreatWarningsAsErrors,NoWarn -nologo` -- Recommended + reconciled TWAE; ns2.0 NoWarn unchanged.
> - `DiffEngine_Disabled=true` default; Shell Governance/Contract traits; `pwsh ./eng/validate-contract-artifacts.ps1`; story-artifact validation; `git diff --check` -- green; no unapproved baseline drift.
>
> **Results (2026-08-08):**
>
> - Pre-activation forced Recommended census: 0 warnings / 0 errors.
> - Activated Release solution build: 0 warnings / 0 errors.
> - Contracts (net10.0 and netstandard2.0), Schema (netstandard2.0), SourceTools (netstandard2.0), and
>   Bench effective MSBuild properties report `AnalysisMode=Recommended` and
>   `TreatWarningsAsErrors=true`; the source TFM documentation `NoWarn` boundary remains unchanged.
> - The Bench override was removed because the pre-activation census and activated Release build both report
>   0 warnings / 0 errors; no Ask First residual appeared.
> - Docs how-to snippet renamed for CA1707 inventory coherence under Recommended (`CommandServiceDispatchCapturesRedactedEvidence`).
>
> ## Dev Agent Record
>
> ### Completion Notes
>
> - The root activation remains built-in SDK analyzers only. No analyzer package, broad CA suppression,
>   root warning-policy weakening, dependency change, generated-output edit, or public/schema baseline
>   update was made.
> - Release Owner evidence is recorded in the canonical analyzer-policy ledger. Any emergency rollback
>   requires separate approval and may remove only the root `AnalysisMode` declaration.
> - Review patches hardened activation evidence (exact commands, typed counts, Schema/SourceTools probes,
>   summary parity) and refreshed the elevation-decision current-configuration notes.
>
> ### File List
>
> - `Directory.Build.props`
> - `tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj`
> - `tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerPolicyGovernanceTests.cs`
> - `docs/how-to/test-generated-components.md`
> - `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json`
> - `_bmad-output/contracts/analyzer-elevation-decision-2026-07-16.md`
> - `_bmad-output/implementation-artifacts/spec-11-23-recommended-analyzer-repository-activation.md`
> - `_bmad-output/implementation-artifacts/11-23-recommended-analyzer-repository-activation.md`
> - `_bmad-output/implementation-artifacts/sprint-status.yaml`
>
> ## Suggested Review Order
>
> **Activation**
>
> - Central Recommended declaration with AnalysisMode-only rollback comment
>   [`Directory.Build.props:34`](../../Directory.Build.props#L34)
>
> - Bench TWAE exception removed; pointer to fixed ledger disposition
>   [`Hexalith.FrontComposer.Shell.Tests.Bench.csproj:8`](../../tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj#L8)
>
> **Governance seals**
>
> - Activated Release vs forced Recommended summary parity
>   [`AnalyzerPolicyGovernanceTests.cs:387`](../../tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerPolicyGovernanceTests.cs#L387)
>
> - Discrete activation evidence with exact census/Release commands
>   [`AnalyzerPolicyGovernanceTests.cs:918`](../../tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerPolicyGovernanceTests.cs#L918)
>
> - Root AnalysisMode must be exactly Recommended
>   [`AnalyzerPolicyGovernanceTests.cs:1555`](../../tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerPolicyGovernanceTests.cs#L1555)
>
> - Schema/SourceTools/Bench effective Recommended + TWAE probes
>   [`AnalyzerPolicyGovernanceTests.cs:1683`](../../tests/Hexalith.FrontComposer.Shell.Tests/Governance/AnalyzerPolicyGovernanceTests.cs#L1683)
>
> **Evidence & docs**
>
> - Story 11.23 activation census and Release Owner rollback posture
>   [`analyzer-policy-exception-ledger-v1.json:77`](../contracts/analyzer-policy-exception-ledger-v1.json#L77)
>
> - Current-facing elevation decision updated for activation
>   [`analyzer-elevation-decision-2026-07-16.md:79`](../contracts/analyzer-elevation-decision-2026-07-16.md#L79)
>
> - How-to snippet renamed under Recommended naming analysis
>   [`test-generated-components.md:75`](../../docs/how-to/test-generated-components.md#L75)
