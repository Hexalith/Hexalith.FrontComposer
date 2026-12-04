---
title: "Epic 6 Retrospective - Customization & Extensibility"
epic: 6
epic_title: "Customization & Extensibility"
date: "2026-06-05"
facilitator: "Amelia (Developer)"
mode: "YOLO / autonomous"
status: "complete"
next_epic: 7
next_epic_title: "Authoring Tooling & Drift Safety"
---

# Team Retrospective - Epic 6: Customization & Extensibility

> **Run mode.** This retrospective was executed autonomously. No live user input was supplied; every
> observation and decision below was synthesized from `../../archive-v6/sprint-status.yaml`, the four Epic 6 story
> files, the Epic 5 retrospective, FC-CUST contract artifacts, planning docs, project docs, and
> source/tests.

## 1. Epic Review

Amelia (Developer): "Administrator, sprint-status shows all four Epic 6 stories are done, so I am
auto-confirming Epic 6 for this retrospective."

Winston (Architect): "The customization model now has a documented resolution order: Level 4
full-view override, then Level 2 template, then generated default body. Level 3 slots compose only
when a body delegates to generated renderers."

Murat (Test Architect): "The key quality result is diagnostic honesty. We separated build analyzer
warnings from registry/startup/runtime diagnostics instead of forcing the epic wording onto the code."

### Delivery Summary

| Metric | Result |
|---|---|
| Stories completed | 4 / 4 |
| Retrospective status before this run | `optional` |
| Primary delivery | FC-CUST Level 2, Level 3, Level 4, and override accessibility diagnostics contracts |
| Production incidents | None recorded |
| Source changes with behavior impact | `ProjectionTemplateMarkerInfo.GetHashCode()` cache-key fix; `CustomizationAccessibilityAnalyzer` registration-discovery race fix; DEBUG + Development contract-mismatch provider/panel path |
| Release build evidence | Each implementation story recorded a clean Release build |
| Test-lane caveat | Exact solution-level VSTest remained locally socket-blocked; focused xUnit v3 in-process lanes and CI remain the evidence model |

### What Went Well

1. **FC-CUST became explicit.** The epic produced separate contracts for Level 2 templates, Level 3
   field slots, Level 4 full-view replacements, and override accessibility diagnostics.

2. **Precedence is now a stable architecture decision.** Story 6.1 recorded the L4 -> L2 -> default
   order, Story 6.3 pinned L4-over-L2 behavior, and Story 6.2 preserved L3 composition inside the
   active body.

3. **Confirm-and-pin avoided unnecessary churn.** Most of the customization surface already existed.
   The team added focused pins and contract artifacts instead of rewriting registries or generated
   output.

4. **Real defects were found because tests targeted invariants.** Story 6.1 exposed a cache-key
   `GetHashCode()` gap. Story 6.4 exposed a registration-discovery race in the accessibility analyzer.

5. **Diagnostic phase honesty improved.** Story 6.2 corrected HFC1038-HFC1041 wording for Level 3,
   Story 6.3 documented HFC1042/HFC1046 as reserved and HFC1043-HFC1045 as registry/startup, and
   Story 6.4 pinned HFC1050-HFC1055 as build analyzer warnings.

### Challenges And Growth Areas

1. **File List drift still recurred.** Stories 6.1, 6.2, and 6.4 all needed review-side corrections
   for omitted E2E/test-summary/sample files. Story 6.3 passed the gate cleanly, proving the process
   can work when changed files are reconciled against git reality before review promotion.

2. **Historical story labels remain noisy.** Source comments still refer to older labels such as
   Story 6-2, 6-3, 6-4, 6-6, and 9-4. The right policy remains edit-only-when-nearby, but story
   records must keep mapping current plan numbers to historical labels.

3. **Diagnostic catalog metadata is ahead of runtime reality.** Some HFC1042-HFC1046 descriptors and
   registry metadata exist in SourceTools, but the live Level 4 path does not emit all of them at
   build time. Epic 7 must account for phase/disposition, not just ID/severity.

4. **Local full-lane verification remains environment-sensitive.** Release builds were clean and
   focused fallback lanes were green, but exact local solution VSTest and browser runs were repeatedly
   blocked by socket permissions.

## 2. Previous-Retro Follow-Through

| Epic 5 action | Epic 6 evidence | Status |
|---|---|---|
| E5-AI-1: add automated File List reconciliation before review promotion | Drift recurred in 6.1, 6.2, and 6.4; 6.3 succeeded after explicit reconciliation | In progress |
| E5-AI-2: keep MCP docs aligned with v1 wire contracts | Epic 6 preserved MCP URI/security/schema boundaries; no MCP doc drift found from customization changes | Completed |
| E5-AI-3: preserve hidden-equivalent and schema-before-side-effect pins in MCP-adjacent changes | Epic 6 did not alter MCP side-effect or security paths | Completed |
| E5-AI-4: record override precedence and accessibility diagnostic boundaries before implementation | Completed through FC-CUST contracts for Level 2, Level 3, Level 4, and HFC1050-HFC1055 | Completed |
| E5-AI-5: clean stale labels only when touching nearby code | Historical labels remain, but records map them honestly without unrelated churn | In progress |

## 3. Key Learnings

- **A cataloged diagnostic ID is not the same as a proven emission path.** Epic 7 tooling must model
  descriptor metadata, build analyzer output, startup registry logs, runtime render diagnostics, and
  reserved IDs separately.
- **Override power needs framework-owned boundaries.** Level 4 can replace a body, but shell,
  lifecycle, loading/empty policy, authorization, telemetry, and dev diagnostics remain owned by
  FrontComposer.
- **Analyzer concurrency needs completion barriers.** Registration-discovered Level 3/4 accessibility
  analysis must read collected component references only after collection is complete.
- **Evidence hygiene has to become mechanical.** Manual File List reconciliation is still failing
  often enough that Epic 7 should treat changed-file inventory as a tooling target.

## 4. Next Epic Preparation - Epic 7

Epic 7 covers authoring tooling and drift safety: `frontcomposer inspect`, `frontcomposer migrate`,
surfacing the HFC diagnostic catalog, opt-in drift detection, and the Testing library host/fakes.

### Dependencies From Epic 6

| Dependency | State | Preparation decision |
|---|---|---|
| FC-CUST precedence | Stable and pinned | `inspect` and docs should report L4 -> L2 -> default, with L3 delegated composition |
| Diagnostic phase split | Important and partially non-build | Diagnostic catalog tooling must represent phase/disposition, not only severity |
| HFC1050-HFC1055 analyzer | Build-time and pinned | `inspect` can rely on build output for these IDs |
| HFC1038-HFC1045 Level 3/4 registry diagnostics | Startup/runtime/call-site today | `inspect` must not claim these are all build diagnostics unless Epic 7 implements and tests a build path |
| Contract mismatch panel | DEBUG + Development only | Tooling/docs must not imply mismatch panels render in Release or non-Development environments |
| File List drift | Repeated process defect | Epic 7 should add or formalize changed-file reconciliation support |

### Critical Path

1. **Model diagnostic phase in Epic 7 tooling.**
   Owner: Architect + Developer.
   Success criteria: catalog/inspect output can distinguish build analyzer diagnostics from
   startup/runtime/reserved diagnostics.

2. **Use FC-CUST contracts as input to inspect output.**
   Owner: Developer.
   Success criteria: generated output inspection reports projection-template manifests and
   customization registration evidence without implying runtime-only diagnostics were emitted by
   SourceTools.

3. **Make changed-file evidence reconciliation mechanical.**
   Owner: QA automation maintainer.
   Success criteria: story-owned changed files, E2E specs, package scripts, test summaries, and sample
   changes are compared against story File Lists before review promotion.

## 5. Action Items

| ID | Category | Action | Owner | Success criteria |
|---|---|---|---|---|
| E6-AI-1 | Tooling | Add diagnostic phase/disposition to Epic 7 inspect/catalog design | Architect + Developer | HFC1038-HFC1046 are not reported as uniformly build-time unless code proves it |
| E6-AI-2 | Process | Convert File List reconciliation into a generated changed-file check | QA automation maintainer | Review no longer discovers omitted E2E/test-summary/sample files after a story claims reconciliation |
| E6-AI-3 | Documentation | Keep FC-CUST docs aligned with implementation phase and precedence | Technical Writer | Architecture/API/diagnostic docs match L4 -> L2 -> default, L3 delegated composition, HFC1050-HFC1055 build analyzer scope, and DEBUG + Development panel gating |
| E6-AI-4 | Maintenance | Clean historical story labels only when editing nearby customization code | Developer | Nearby touched comments use current contract names without unrelated churn |
| E6-AI-5 | Testing | Preserve focused invariant tests for customization cache keys, analyzer registration discovery, and L4-over-L2 precedence | Test Architect | Future customization changes keep these pins green or update contracts intentionally |

## 6. Significant Discovery Check

Epic 6 surfaced one planning-relevant discovery for Epic 7: the diagnostic catalog cannot be treated
as a flat list of build diagnostics. Some IDs are true SourceTools analyzer/generator diagnostics,
some are startup/runtime registry diagnostics, and some are reserved catalog entries. Epic 7 Story 7.3
and `frontcomposer inspect` should model this explicitly.

Epic 7 does not need a full replan, but its diagnostic stories need an input constraint: "cataloged"
does not mean "build-emitted." Any tooling text or JSON schema that exposes diagnostics should be able
to preserve phase and disposition.

## 7. Readiness Assessment

| Dimension | Status |
|---|---|
| Story completion | Ready: 4/4 Epic 6 stories done |
| Testing and quality | Ready with caveat: Release builds and focused lanes are green; exact local solution-level VSTest and browser execution remain socket-blocked in this environment |
| Deployment/release | Library/tooling surface changed; no separate service deployment applies |
| Stakeholder acceptance | Ready by story review evidence: all Epic 6 reviews ended with no critical/high blockers after corrections |
| Technical health | Ready for Epic 7, with diagnostic phase modeling and evidence reconciliation called out as entry constraints |

## 8. Documentation Verification And Updates

The following documentation was reviewed after the retrospective against current story evidence,
source, tests, and FC-CUST contracts. Updates were applied only where a discrepancy or important
implementation learning was verified.

| Document | Verification | Decision |
|---|---|---|
| `_bmad-output/project-docs/architecture.md` | It mentioned Levels 2-4 customization but omitted the now-pinned L4 -> L2 -> default order, L3 delegated composition, diagnostic phase split, and DEBUG + Development mismatch panel gate. Verified against `RazorEmitter`, FC-CUST contracts, `CustomizationAccessibilityAnalyzer`, and `AddFrontComposerDevMode`. | Updated |
| `_bmad-output/project-docs/api-contracts.md` | The diagnostic table still grouped HFC1042-HFC1049 as reserved and did not distinguish Level 3/4 runtime/startup diagnostics from HFC1050-HFC1055 build analyzer warnings. Verified against registry source and analyzer tests. | Updated |
| `_bmad-output/project-context.md` | Agent context did not carry FC-CUST precedence or diagnostic phase/gating rules, which are now foundational implementation learnings. Verified against FC-CUST contracts and shell/source tools code. | Updated |
| `docs/diagnostics/HFC1042.md` | Page claimed SourceTools emission, but HFC1042 is reserved/catalog-only today for Level 4 projection type validation. | Updated |
| `docs/diagnostics/HFC1043.md` | Page claimed SourceTools emission, but live behavior is startup registry validation for invalid Level 4 components. | Updated |
| `docs/diagnostics/HFC1044.md` | Page claimed SourceTools emission, but live behavior is startup registry hard-fail for duplicate different Level 4 components. | Updated |
| `docs/diagnostics/HFC1045.md` | Page claimed SourceTools emission, but live behavior is startup registry contract-version validation with minor drift accepted. | Updated |
| `docs/diagnostics/HFC1046.md` | Page claimed active SourceTools emission, but HFC1046 is reserved/adjacent and active accessibility checks are HFC1050-HFC1055. | Updated |
| `docs/diagnostics/HFC1050.md` through `HFC1055.md` | Pages used generic validation/runtime wording; implementation proves build-time SourceTools analyzer warnings with specific trigger/fix patterns. | Updated |
| `docs/diagnostics/diagnostic-registry.json` | Reviewed as a possible discrepancy. Current code still defines SourceTools descriptors for these IDs, and Stories 6.3/6.4 assign catalog metadata reconciliation to the diagnostic catalog owner. | No update |
| `src/Hexalith.FrontComposer.SourceTools/AnalyzerReleases.Unshipped.md` | Reviewed because Story 6.3 flagged historical diagnostic labeling. It is code/release metadata, not adopter docs, and still matches descriptor allocation. | No update |
| `docs/how-to/customization-gradient-cookbook.md` | Current guidance already states the customization gradient and framework-owned Level 4 boundaries; no verified mismatch from Epic 6 implementation. | No update |
| `_bmad-output/project-docs/component-inventory.md` | Dev-mode section already scopes `FcCustomizationDiagnosticPanel` to DEBUG + `IsDevelopment()` and lists registry services accurately. | No update |
| README / ONBOARDING / CONTRIBUTING / sample README | No Epic 6 customization API/configuration instructions were present, so no drift was found. | No update |

## 9. Closure

Amelia (Developer): "Epic 6 is reviewed and ready to close. The customization surface is no longer
just code that happens to exist; it has contracts, precedence, analyzer scope, and runtime boundaries."

Paige (Technical Writer): "The docs audit is bounded. We corrected verified phase and precedence
drift, and left descriptor-registry metadata to the catalog owner because the code still allocates
those descriptors."

Murat (Test Architect): "The next quality step is tooling. File List reconciliation and diagnostic
phase modeling both belong naturally in Epic 7."
