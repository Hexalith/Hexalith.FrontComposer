---
title: "Epic 7 Retrospective - Authoring Tooling & Drift Safety"
epic: 7
epic_title: "Authoring Tooling & Drift Safety"
date: "2026-06-05"
facilitator: "Amelia (Developer)"
mode: "YOLO / autonomous"
status: "complete"
next_epic: null
next_epic_title: null
---

# Team Retrospective - Epic 7: Authoring Tooling & Drift Safety

> **Run mode.** This retrospective was executed autonomously. No live user input was supplied; every
> observation and decision below was synthesized from `../../archive-v6/sprint-status.yaml`, Epic 7 story files,
> story review notes, Epic 6 retrospective commitments, contracts, planning docs, project docs, and
> implementation code.

## 1. Epic Review

Amelia (Developer): "Administrator, sprint-status shows all five Epic 7 stories are done, so I am
auto-confirming Epic 7 for this retrospective."

Winston (Architect): "The epic converted a loose developer-tooling surface into explicit contracts:
CLI inspect, CLI migrate, diagnostic catalog governance, drift baseline detection, and the Testing
library host."

Murat (Test Architect): "The strongest pattern was confirm-and-pin with adversarial review. Every
story started from existing brownfield behavior, then either proved it or corrected a narrow gap."

### Delivery Summary

| Metric | Result |
|---|---|
| Stories completed | 5 / 5 |
| Retrospective status before this run | `optional` |
| Primary delivery | FC-CLI-INSPECT, FC-CLI-MIGRATE, FC-DIAGNOSTICS-CATALOG, FC-DRIFT-DETECTION-BASELINE, and FC-TESTING-LIBRARY-HOST contracts |
| Production incidents | None recorded |
| Source changes with behavior impact | CLI inspect summary/severity/path fixes; CLI migrate `.sln` path and text diff-budget fixes; one drift alias test pin; Testing query not-modified API, host initialization, evidence, and redaction fixes |
| Release build evidence | Each implementation story recorded clean focused build evidence; Story 7.5 re-verified the Release solution build |
| Test-lane caveat | Exact local VSTest remained socket-blocked; focused direct xUnit v3 in-process lanes were used and named environmental blockers explicitly |

### What Went Well

1. **Epic 6 diagnostic-phase lessons were applied.** Stories 7.1 and 7.3 preserved the distinction
   between build analyzer diagnostics, startup/runtime registry diagnostics, reserved catalog rows,
   and synthetic migration sidecar evidence.

2. **CLI contracts became precise.** `inspect` now documents generated manifest-file count semantics,
   post-filter fail flags, sidecar sanitization, and severity threshold filtering. `migrate` now
   documents dry-run/apply, safe write paths, diff budgets, and the synthetic-only HFCM9002 boundary.

3. **Review found real product-quality issues.** The epic closed low-to-high findings: text/JSON
   summary parity, `--severity hidden` include-all semantics, text diff aggregate budgeting, stale
   evidence counts, and Testing redaction for secret values containing commas.

4. **Drift detection stayed architecture-safe.** Story 7.4 proved the existing opt-in pipeline,
   preserved `LoadDriftBaselines` incremental isolation, and kept HFC1070 as the only legitimate
   `CompilationProvider`-based adjacent diagnostic.

5. **The Testing package became adopter-ready.** Story 7.5 pinned host wiring, direct composition,
   deterministic fakes, not-modified query/page paths, redaction, public API baseline policy, package
   contents, and clean-consumer behavior.

### Challenges And Growth Areas

1. **File List drift improved but did not disappear.** Stories 7.3 and 7.5 still needed review-side
   File List corrections for E2E, package, or modified source files. Epic 6 action E6-AI-2 remains
   incomplete.

2. **Historical Story 9 labels are still confusing.** Drift and migration sidecar code/docs still
   contain older Story 9 references. The team correctly recorded these as provenance or label debt,
   but user-facing docs must avoid sending adopters to obsolete story ownership.

3. **Evidence records are still manually curated.** Story 7.4 review corrected stale pass counts in
   contract and test-summary artifacts. This is a process issue, not a code issue.

4. **Local default test execution remains environment-sensitive.** The team has a workable fallback
   through direct xUnit v3 in-process execution, but every story must continue naming exact blocked
   lanes rather than treating a socket failure as generic success.

## 2. Previous-Retro Follow-Through

| Epic 6 action | Epic 7 evidence | Status |
|---|---|---|
| E6-AI-1: add diagnostic phase/disposition to inspect/catalog design | Completed through FC-CLI-INSPECT and FC-DIAGNOSTICS-CATALOG contracts; HFC1038-HFC1046 and HFCM9002 caveats preserved | Completed |
| E6-AI-2: make changed-file reconciliation mechanical | Reviews still found omissions in 7.3 and 7.5; no generated check was introduced | In progress |
| E6-AI-3: keep FC-CUST docs aligned with implementation phase and precedence | Epic 7 did not regress FC-CUST docs; diagnostic tooling continued to use the phase model | Completed |
| E6-AI-4: clean historical labels only when touching nearby code | Historical Story 9 labels remain in drift/migration provenance; user-facing docs were audited and updated where stale | In progress |
| E6-AI-5: preserve focused invariant tests | Epic 7 continued the focused direct-lane pattern and added narrow pins instead of broad rewrites | Completed |

## 3. Key Learnings

- **Confirm-and-pin works when the contract is explicit.** The successful stories first named the
  v1 contract, then pinned only the missing evidence or narrow bug.
- **Text output must be treated as an API.** JSON paths were usually better specified; review found
  parity gaps in text summaries and migration diff budgets.
- **"Hidden" means include-all, not just the lowest canonical severity.** Sidecar input can contain
  non-canonical values, so filters need a total-input model.
- **Synthetic evidence must stay labeled synthetic.** HFCM9002 sidecar handling is useful today, but
  no production SourceTools emitter exists yet.
- **Testing utilities need privacy review.** Assertion helpers can leak sensitive data just as easily
  as runtime logs if redaction is too naive.

## 4. Next Epic Preparation

No Epic 8 is currently defined in `_bmad-output/initiative-frontcomposer/archive-v6/epics.md`. The next planning
activity should start from the Epic 7 contracts and the documentation audit below.

### Carry-Forward Constraints

| Constraint | Source | Decision |
|---|---|---|
| File List reconciliation still needs automation | 7.3 and 7.5 review corrections | Keep as a critical process action before future story automation |
| HFCM9002 remains synthetic-only | CLI migrate contract and SourceTools search | Do not document adopter builds as producing HFCM9002 sidecars until production emission exists |
| VSTest socket failures are local environmental blockers | Stories 7.1-7.5 | Continue using direct xUnit v3 in-process lanes locally and record blocked VSTest lanes by exact error |
| Testing package public API is intentionally pinned | Story 7.5 PublicAPI baseline | Any new Testing helper must update `PublicAPI.Shipped.txt` intentionally |

## 5. Action Items

| ID | Category | Action | Owner | Success criteria |
|---|---|---|---|---|
| E7-AI-1 | Process | Add a generated changed-file vs story File List reconciliation check before review promotion | QA automation maintainer | Review does not discover omitted story-owned files after a story claims reconciliation |
| E7-AI-2 | Documentation | Remove stale historical story ownership from adopter-facing CLI and Testing docs where Epic 7 established current behavior | Technical Writer | README/how-to docs describe current contracts without obsolete Story 9 ownership language |
| E7-AI-3 | Testing | Treat text output parity as contract coverage for CLI commands | Test Architect | Future CLI stories include text and JSON pins for shared summary, filtering, and budget behavior |
| E7-AI-4 | Architecture | Keep HFCM9002 production emission as an explicit future design item if Product still wants generated migration sidecars | Architect + Product Owner | A future story either implements a SourceTools emitter with tests or removes adopter-facing promises |
| E7-AI-5 | Security | Keep evidence redaction tests for command/query/page/fault output in the default Testing lane | Developer | Secret, tenant, user, oversized payload, and punctuation-heavy secret values remain redacted |

## 6. Significant Discovery Check

No current Epic 8 plan exists, so there is no downstream epic to replan. Epic 7 did surface two
planning-relevant discoveries:

1. `HFCM9002` is still synthetic/test-fixture evidence only. Any future migration-diagnostic work
   must explicitly decide whether SourceTools should emit production migration sidecars.
2. The Testing library now has a deliberate public not-modified query API and a stricter redaction
   contract. Future docs and examples should use those APIs rather than treating fakes as generic
   success-only stubs.

## 7. Readiness Assessment

| Dimension | Status |
|---|---|
| Story completion | Ready: 5/5 Epic 7 stories done |
| Testing and quality | Ready with caveat: focused lanes and Release builds are green; solution-level VSTest remains locally socket-blocked |
| Deployment/release | Library/tooling package changes only; no service deployment applies |
| Stakeholder acceptance | Ready by story review evidence: all Epic 7 reviews ended with no critical/high blockers after corrections |
| Technical health | Ready for future planning, with File List automation and HFCM9002 production-emission ownership carried forward |

## 8. Documentation Verification And Updates

The following documentation was reviewed after the retrospective against current story evidence,
source, tests, and Epic 7 contracts. Updates were applied only where a discrepancy or important
implementation learning was verified.

| Document | Verification | Decision |
|---|---|---|
| `_bmad-output/project-docs/api-contracts.md` | CLI inspect section omitted threshold semantics, `hidden` include-all behavior, post-filter fail behavior, and v1 `mcpManifestEntries` file-count semantics. Drift option table omitted accepted `Information`. Verified against `InspectCommand`, drift code, and contracts. | Updated |
| `_bmad-output/project-context.md` | Source-generator rules still said per-command output is `6-7` files. Live generator and API docs prove 7 non-page files plus optional page. | Updated |
| `_bmad-output/project-docs/project-scan-report.json` | Scan summary carried the same stale `[Command]->6-7 files` shorthand. | Updated |
| `src/Hexalith.FrontComposer.Cli/README.md` | HFCM9002 section implied SourceTools-written sidecars while also saying the path was synthetic and referenced historical Story 9 ownership. Source search and Epic 7 contracts prove no production emitter exists. | Updated |
| `src/Hexalith.FrontComposer.Testing/README.md` | README omitted newly pinned not-modified query/page behavior, fault modes, public API baseline, and redaction guarantees. Verified against Story 7.5 contract and Testing source. | Updated |
| `docs/how-to/test-generated-components.md` | How-to only mentioned success-path fakes; Story 7.5 added public `TestQueryService.NotModifiedWith<T>()` and pinned page not-modified evidence. | Updated |
| `_bmad-output/project-docs/component-inventory.md` | Reviewed as a possible discrepancy. Its Testing rows are high-level and still accurate after Story 7.5. | No update |
| `_bmad-output/project-docs/architecture.md` | Reviewed for Epic 7 architecture changes. It already describes CLI/Testing as consumer leaves, drift P12, and 7 non-page command files. | No update |
| `docs/diagnostics/README.md` and `docs/diagnostics/diagnostic-registry.json` | Reviewed because Story 7.3/7.4 touched catalog governance. Registry/descriptors/docs stubs are still the authoritative generated-diagnostics metadata; no code/docs discrepancy requiring manual edit was found. | No update |

## 9. Closure

Amelia (Developer): "Epic 7 is reviewed and ready to close. The developer-confidence toolchain now
has explicit contracts and review-backed evidence."

Paige (Technical Writer): "The docs audit corrected verified drift and left generated catalog
governance alone where the code still matches the registry."

Murat (Test Architect): "The next quality improvement is mechanical evidence reconciliation. The
review pattern is working, but file inventory should not depend on memory."
