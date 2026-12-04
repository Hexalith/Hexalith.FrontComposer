---
title: "Epic 10 Retrospective - Tooling Governance Follow-Through"
epic: 10
epic_title: "Tooling Governance Follow-Through"
date: "2026-07-05"
facilitator: "Amelia (Developer)"
mode: "YOLO / autonomous"
status: "complete"
next_epic: 11
next_epic_title: "Architecture Review Remediation"
---

# Team Retrospective - Epic 10: Tooling Governance Follow-Through

> **Run mode.** This retrospective was executed autonomously. No live user input was supplied; every
> observation and decision below was synthesized from `../../archive-v6/sprint-status.yaml`, Epic 10 story files,
> story review notes, the Epic 7 and Epic 8 retrospectives, the Epic 10 correct-course proposal,
> architecture/project documentation, contracts, and implementation code.

## 1. Epic Review

Amelia (Developer): "Administrator, sprint-status shows all five Epic 10 stories are done, so I am
auto-confirming Epic 10 for this retrospective."

Alice (Product Owner): "This epic did what it was created to do: turn prior retrospective action
items into tracked, reviewable work without reopening completed Epic 7 stories."

Winston (Architect): "The strongest outcome is honesty. The HFCM9002 decision is explicit, CLI
text output is guarded like JSON where it matters, and docs now separate current contracts from
historical provenance."

Murat (Test Architect): "The Testing redaction story found and fixed a real privacy regression in
review. That is exactly why default-lane evidence matters."

### Delivery Summary

| Metric | Result |
|---|---|
| Stories completed | 5 / 5 |
| Retrospective status before this run | `optional` |
| Primary delivery | Story artifact reconciliation gate, adopter-facing historical-label cleanup, CLI text-output parity guards, HFCM9002 production-emission decision, and Testing evidence redaction default-lane coverage |
| Production incidents | None recorded |
| Source changes with behavior impact | `eng/validate-story-artifacts.py`, story-automator review verifier/guidance, CLI and E2E tests, HFCM9002 decision artifact, Testing redaction implementation/tests, and focused docs/contracts |
| Verification evidence | Focused Python, CLI, SourceTools, Testing, and Playwright lanes passed where applicable; story artifact validation passed for all Epic 10 stories after review reconciliation |
| Test-lane caveat | Broad solution VSTest/MSBuild lanes remain locally blocked by socket and restricted-network conditions; story records identify focused fallbacks and CI authority |

### What Went Well

1. **Retrospective action items became executable stories.** Epic 10 mapped each Epic 7 carry-forward
   action to a concrete story and acceptance criteria instead of leaving the work as process memory.

2. **The mechanical evidence gate immediately changed behavior.** Stories 10.2 through 10.5 used
   `eng/validate-story-artifacts.py` to separate story-owned changes from unrelated dirty workspace
   drift, and review completion now fails closed with `artifact_validation_failed`.

3. **Audit-first documentation avoided blind rewrites.** Story 10.2 changed adopter-facing stale
   labels while retaining legitimate provenance in diagnostic metadata, source comments, and
   internal references.

4. **CLI hardening stayed scoped to contract risk.** Story 10.3 added text-output parity coverage
   for summaries, filtering, fail flags, and diff budgets without treating terminal text as a full
   schema or changing CLI runtime behavior unnecessarily.

5. **HFCM9002 moved from ambiguity to a recorded decision.** Story 10.4 selected the not-approved
   production-emission path because no explicit Product + Architecture approval artifact existed,
   then guarded the synthetic/manual-only boundary.

6. **Testing redaction review found a real defect.** Story 10.5's review caught tenant/user leaks
   through JSON property names after the structural redaction rewrite; the fix restored whole-payload
   tenant/user replacement and raised the default Testing lane to 30/30.

### Challenges And Growth Areas

1. **Broad validation remains environment-sensitive.** Multiple stories could not run the standard
   filtered solution lane locally because of MSBuild/VSTest socket restrictions or restricted NuGet
   audit access. The story records handled this honestly, but the pattern remains operational noise.

2. **Concurrent dirty workspace state complicated evidence gates.** Stories 10.3 through 10.5 had
   to document unrelated Shell, CI, pact, sample, and Testing package-boundary drift so the new gate
   would not force fake story ownership.

3. **Contract docs can drift after implementation review fixes.** The Testing host contract still
   described the pre-Story-10.5 delimiter-aware redaction algorithm until this retrospective's doc
   verification pass corrected it.

4. **Story 10.1 exposed tooling ownership friction.** The first implementation pass recorded a
   blocked `.agents` edit path, and the review later completed the gate integration when those files
   were writable. Future process-tooling stories should verify writable roots before claiming a full
   automation loop.

## 2. Follow-Through Analysis

No Epic 9 retrospective exists yet, and Epic 9 remains partially open. Epic 10 is therefore assessed
against the Epic 7 and Epic 8 follow-through commitments it was created to close.

| Prior action | Epic 10 evidence | Status |
|---|---|---|
| E7-AI-1 / E8-AI-3: make changed-file vs File List reconciliation mechanical before review completion | Story 10.1 extended `eng/validate-story-artifacts.py`, updated review workflow guidance, and wired `artifact_validation_failed` into story-automator review completion | Done |
| E7-AI-2: remove stale historical ownership from adopter-facing CLI, diagnostics, and Testing docs | Story 10.2 cleaned migration, CLI, diagnostics, and concept docs while documenting retained provenance | Done |
| E7-AI-3: treat CLI text output parity as contract coverage | Story 10.3 added inspect/migrate text parity tests and process-boundary E2E coverage for the shared behavior boundary | Done |
| E7-AI-4: keep HFCM9002 production emission as an explicit design decision | Story 10.4 recorded production emission as not approved and added CLI/E2E governance against normal-build sidecar promises | Done |
| E7-AI-5: keep Testing evidence redaction in the default lane | Story 10.5 added default-lane redaction matrix coverage and fixed structural redaction leaks | Done |

## 3. Key Learnings

- **A review gate is stronger when it is executable.** Story status, File List, dirty-worktree
  classification, and checked-task evidence are now validated mechanically instead of relying on
  reviewer memory.
- **Documentation cleanup needs classification, not global replacement.** Epic 10 preserved valid
  historical provenance while removing current-contract wording that would confuse adopters.
- **Human-readable CLI output is a contract at selected boundaries.** Summary counts, fail flags,
  filters, and budget markers deserve parity tests; JSON-only structural fields do not need to be
  duplicated in text.
- **A negative decision is still architecture work.** Recording HFCM9002 production emission as not
  approved prevented docs from implying a capability that SourceTools does not implement.
- **Privacy fixes need adversarial shapes.** Tenant/user values can leak through dictionary keys and
  property names, not only through scalar JSON values.

## 4. Next Epic Preparation

Amelia (Developer): "Epic 11 is already defined as Architecture Review Remediation. It is independent
of Epic 10, but several Epic 10 lessons apply directly to how we should enter it."

Winston (Architect): "The hard gates are already visible: Story 11.7 needs the route-contract
decision before any 11.x story starts, and Story 11.8 needs the Contracts kernel split sign-off
before that story begins."

Murat (Test Architect): "Story 11.5 should reuse the Epic 8 and Epic 10 lesson: rendered-DOM proof
and mechanical evidence gates need to be part of the story, not review archaeology."

### Epic 11 Dependencies And Readiness

| Area | Readiness assessment |
|---|---|
| Route contract | Not ready until existing `E11-AI-1` is resolved: choose the canonical command/projection route family and pin it |
| Contracts kernel split | Not ready for Story 11.8 until existing `E11-AI-2` sign-off is recorded |
| Testing harness work | Ready to plan with Epic 10 redaction evidence as input; Story 11.6 should avoid weakening redaction and should consider external-path evidence explicitly |
| Visual conformance work | Ready to plan with Epic 8 rendered-DOM lesson and Story 10.1 mechanical gate |
| Documentation discipline | Ready, with one new expectation: contract docs must be checked after review-time implementation fixes |

## 5. Action Items

| ID | Category | Action | Owner | Success criteria |
|---|---|---|---|---|
| E10R-AI-1 | Process | Keep `artifact_validation_failed` as a hard review-completion blocker and track any false positives as validator fixes, not manual bypasses | QA automation maintainer | Story review cannot finish when changed files, File List, task evidence, or unrelated-drift classification is inconsistent |
| E10R-AI-2 | Documentation | Add contract-doc verification to post-story or post-epic sweeps whenever review fixes change implementation behavior | Technical Writer | Contract docs describe the implementation after review fixes, not only the pre-review design |
| E10R-AI-3 | Testing | Carry the Testing evidence privacy lesson into Epic 11.6, including property-name/dictionary-key cases and external-path evidence where the harness emits paths | Test Architect | Epic 11.6 test design preserves Story 10.5 redaction guarantees and closes any documented path-evidence gap |
| E10R-AI-4 | Architecture/Product | Resolve the existing Epic 11 route-contract decision before starting 11.x story creation | Architect + Product Owner | `E11-AI-1` is marked done with a recorded canonical route family and an e2e pin target |

Existing Epic 11 action items remain authoritative for the route-contract and Contracts-kernel gates.

## 6. Significant Discovery Check

Epic 10 does not invalidate Epic 11's plan. It does add three planning constraints:

1. **Mechanical gates are now part of the process baseline.** Epic 11 story records should expect the
   Story 10.1 validator and review-completion gate.
2. **Contract docs must be verified after review fixes.** The Testing host contract drift found in
   this retro shows that implementation review can change behavior after the initial doc decision.
3. **Testing privacy evidence should include identifier-bearing keys, not only values.** Story 11.6
   should preserve that model when it expands harness failure modes.

No Epic 11 story text needs to be rewritten during this retrospective. The current plan already
contains the two main decision gates and the Testing harness story that can absorb the privacy lesson.

## 7. Readiness Assessment

| Dimension | Status |
|---|---|
| Story completion | Ready: 5/5 Epic 10 stories done |
| Testing and quality | Ready with caveat: focused lanes passed; broad solution lanes remain locally blocked and CI-authoritative |
| Deployment/release | Framework/tooling/package changes only; no service deployment applies |
| Stakeholder acceptance | Ready by story review evidence: every story ended with no critical/high blockers after review fixes |
| Technical health | Ready, with Epic 11 decision gates still blocking the next epic's start |

## 8. Documentation Verification And Updates

The following documentation was reviewed after the retrospective against story evidence and current
implementation code. Updates were applied only where a discrepancy was verified.

| Document | Verification | Decision |
|---|---|---|
| `_bmad-output/contracts/fc-testing-library-host-contract-2026-06-05.md` | Contract still described delimiter-aware JSON-string/scalar redaction and old 23/23 evidence, but code now uses structural JSON DOM redaction plus whole-payload tenant/user replacement and the Testing lane is 30/30. | Updated |
| `src/Hexalith.FrontComposer.Testing/README.md` | Generic redaction statement matches the implementation; it does not describe the obsolete algorithm. | No update |
| `docs/how-to/test-generated-components.md` | Generic redaction guidance matches the package behavior and examples. | No update |
| `_bmad-output/contracts/fc-cli-migrate-contract-2026-06-05.md` | Contract already states HFCM9002 is synthetic/test-fixture sidecar evidence only and that no production SourceTools emitter exists. | No update |
| `src/Hexalith.FrontComposer.Cli/README.md` | README already says adopter builds do not yet produce production SourceTools HFCM9002 sidecars. | No update |
| `_bmad-output/project-docs/api-contracts.md` | CLI inspect/migrate summaries do not promise normal-build HFCM9002 production emission and remain consistent with Story 10.3/10.4 behavior. | No update |
| `docs/reference/cli.md` | Current CLI reference describes fail flags and JSON output without stale Story 9 ownership or HFCM9002 production-emitter promises. | No update |
| `docs/reference/diagnostics/index.md` | Diagnostics reference now uses registry/reference-contract language rather than stale Story 9 current-ownership wording. | No update |
| `_bmad-output/initiative-frontcomposer/legacy-evidence/story-review-reconciliation-checklist.md` | Checklist includes the baseline-aware validator command, documented-unrelated convention, and promotion gate expectation. | No update |
| `.agents/skills/bmad-story-automator-review/instructions.xml` and `checklist.md` | Review instructions/checklist now require `validate-story-artifacts.py` and describe the non-zero exit as a mechanical gate. | No update |

## 9. Closure

Amelia (Developer): "Epic 10 is reviewed and ready to close. The important outcome is that the team
converted retrospective memory into executable guardrails."

Paige (Technical Writer): "The only verified documentation drift was the Testing host contract, and
that is now corrected. Other proposed updates were discarded because code and docs already matched."

Murat (Test Architect): "The next quality move is to keep these gates active in Epic 11 and avoid
watering down privacy evidence when the Testing harness grows."
