---
title: "Epic 4 Retrospective - Safe & Concurrent Command Execution"
epic: 4
epic_title: "Safe & Concurrent Command Execution"
date: "2026-06-05"
facilitator: "Amelia (Developer)"
mode: "YOLO / autonomous"
status: "complete"
next_epic: 5
next_epic_title: "AI-Agent (MCP) Surface"
---

# Team Retrospective - Epic 4: Safe & Concurrent Command Execution

> **Run mode.** This retrospective was executed autonomously. No live user input was supplied; every
> observation and decision below was synthesized from `../../archive-v6/sprint-status.yaml`, the five Epic 4 story
> files, the Epic 3 retrospective, `epics.md`, project documentation, contracts, and source/tests.

## 1. Epic Review

Amelia (Developer): "Administrator, sprint-status shows all five Epic 4 stories are done, so I am
auto-confirming Epic 4 for this retrospective."

Alice (Product Owner): "The operator can now submit destructive, protected, and rapid commands with
clear safety feedback instead of relying on implicit discipline."

Winston (Architect): "The important result is ordering. Authorization, destructive confirmation,
FC-CNC admission, EventStore dispatch retry, pending registration, and polling each own a bounded
place in the command path."

### Delivery Summary

| Metric | Result |
|---|---|
| Stories completed | 5 / 5 |
| Retrospective status before this run | `optional` |
| Primary delivery | Destructive confirmation, full-page abandonment guard, FC-CNC block-not-queue policy, FC-AUTH policy gating, and FC-RETRY pre-accept retry/degraded handling |
| Production incidents | None recorded |
| New generated snapshot drift | Intentional command-form snapshots for FC-CNC and retry warning rendering only |
| Release build evidence | Every implementation story recorded a clean Release build under TWAE |
| Test-lane caveat | Local solution-level VSTest remained environment-sensitive; stories used focused lanes and xUnit v3 in-process fallback where sockets or network restrictions blocked exact commands |

### What Went Well

1. **Safety ordering stayed explicit.** Story 4.5 re-ran the Story 4.1 destructive, Story 4.2
   abandonment, Story 4.3 FC-CNC, and Story 4.4 authorization guardrails after retry changes, which
   prevented retry from moving ahead of authorization or pending-state boundaries.

2. **FC-CNC made the v1 fallback concrete.** Story 4.3 recorded block-not-queue as the one-at-a-time
   policy, added a circuit-local `CommandExecutionAdmissionGate`, and proved denied local submits do
   not dispatch lifecycle, pending-state, or EventStore side effects.

3. **Authorization became both presentational and enforced.** Story 4.4 pinned
   `FcAuthorizedCommandRegion`, generated protected forms, command palette filtering, direct
   dispatch decoration, and policy catalog validation without changing the broader ASP.NET Core
   authorization model.

4. **Retry was intentionally narrow.** Story 4.5 limited retry to EventStore pre-accept transient
   failures, reused the same `MessageId` across attempts, and kept slow accepted commands on the
   existing pending polling and `NeedsReview` path.

5. **Accessibility and localization got real review pressure.** The final review caught a French
   fallback gap for retry-exhaustion copy, and `FcPendingCommandSummary` now announces active pending
   entries plus rejected and needs-review summaries.

### Challenges And Growth Areas

1. **File List drift still recurred.** Story 4.3, Story 4.4, and Story 4.5 each needed review-side
   File List corrections. This continues the Epic 2 and Epic 3 process weakness.

2. **Initial tests sometimes proved too little.** Story 4.5's first same-`MessageId` retry test used
   a constant ULID factory and could not catch per-attempt ID regeneration. Review strengthened it
   with a counting factory.

3. **Generated-code behavior now carries more cross-cutting ordering.** The command form emitter is
   doing more: auth, `BeforeSubmit`, re-auth, FC-CNC, lifecycle, dispatch, pending registration, and
   warning reset behavior. The behavior is pinned, but future changes need explicit ordering tests.

4. **Story-number drift remains in code comments.** Some implementation comments still reference
   historical story labels. The behavior is correct, but the comments make future investigation
   noisier.

## 2. Previous-Retro Follow-Through

| Epic 3 action | Epic 4 evidence | Status |
|---|---|---|
| E3-AI-1: add an automated File List reconciliation check | File List gaps recurred in three Epic 4 reviews | Not solved |
| E3-AI-2: update docs that still describe command output, lifecycle, or polling using old wording | Post-retro doc audit below verified and updated current drift | Completed in this run |
| E3-AI-3: add an FC-CNC decision note before Story 4.3 | `_bmad-output/contracts/fc-cnc-one-at-a-time-execution-policy-2026-06-04.md` records block-not-queue v1 | Completed |
| E3-AI-4: preserve `MessageId`-first resolution in retry/concurrency work | Story 4.5 reuses one `MessageId` across retry attempts and keeps EventStore status by pending `MessageId` | Completed |
| E3-AI-5: normalize test evidence language for blocked local runs | Epic 4 consistently recorded focused fallback evidence and known local blockers, though the pattern remains manual | Mostly completed |

## 3. Key Learnings

- **Confirm-and-pin remains effective for brownfield surfaces.** Stories 4.1 and 4.2 added high-value
  guardrails around existing destructive and abandonment behavior without production churn.
- **Policy decisions need two gates.** Presentation-only authorization is not enough; Story 4.4
  correctly kept `AuthorizingCommandServiceDecorator` as the dispatch backstop.
- **Concurrency policy is a side-effect boundary, not just a disabled button.** FC-CNC matters because
  denied submits return before lifecycle mutation, pending registration, and HTTP dispatch.
- **Retry must not blur "not accepted" and "accepted but slow."** Pre-accept retry exhaustion resets
  the generated form to `Idle`; accepted commands remain pending and may later become `NeedsReview`.
- **Review tests should fail for the exact invariant.** The same-`MessageId` lesson from Story 4.5
  should be reused for MCP command identity tests in Epic 5.

## 4. Next Epic Preparation - Epic 5

Epic 5 covers the AI-agent MCP surface: dynamic command tools, lifecycle subscription, projection and
skill-corpus resources, fail-closed security gates, and schema fingerprint negotiation.

### Dependencies From Epic 4

| Dependency | State | Preparation decision |
|---|---|---|
| Generated command safety ordering | Implemented and pinned | MCP command invocation must not bypass authorization, validation, server-controlled identity injection, or schema negotiation |
| FC-AUTH policy metadata | Implemented and pinned | Treat `[RequiresPolicy]` as a generated descriptor input for MCP admission, but keep host policy evaluation authoritative |
| FC-RETRY scope | Implemented for Shell EventStore dispatch only | Do not introduce MCP tool retry policy in Epic 5 unless a separate MCP contract explicitly owns it |
| Pending command identity | Stable from Epic 3 and preserved in Epic 4 | Lifecycle subscription should accept `messageId` or `correlationId`, but side-effecting calls must still inject framework identity server-side |
| Opaque failure discipline | Reinforced by FC-AUTH and FC-RETRY | MCP auth/tenant/schema failures should remain indistinguishable where the plan requires hidden-equivalent responses |

### Critical Path

1. **Define the MCP command invocation ordering before implementing Story 5.1.**
   Owner: Developer + Architect.
   Success criteria: admission, schema negotiation, arg validation, derivable injection, DataAnnotations,
   dispatch, and lifecycle tracking order is explicit and pinned.

2. **Keep Shell retry policy out of MCP v1 unless intentionally contracted.**
   Owner: Product + Developer.
   Success criteria: MCP docs and tests state whether tools rely on the underlying command service
   behavior or add no extra retry loop.

3. **Use strong identity tests for MCP tools.**
   Owner: Test Architect.
   Success criteria: tests prove `TenantId`, `UserId`, `MessageId`, and `CorrelationId` are not
   accepted from agent input and are injected server-side.

4. **Close or automate File List reconciliation.**
   Owner: QA automation maintainer.
   Success criteria: the next completed story has no review-side File List correction.

## 5. Action Items

| ID | Category | Action | Owner | Success criteria |
|---|---|---|---|---|
| E4-AI-1 | Process | Add a story-file File List reconciliation check before review promotion | QA automation maintainer | Changed files from `git diff --name-only` are reconciled against the story File List before review |
| E4-AI-2 | Testing | Strengthen identity-invariant tests so constant factories cannot hide regeneration bugs | Test Architect | New identity tests fail if a command path regenerates `MessageId` or accepts server-controlled identity from caller input |
| E4-AI-3 | Documentation | Keep command safety docs aligned with FC-CNC, FC-AUTH, and FC-RETRY implementation | Technical Writer | Project docs and skill-corpus guidance match live source and contracts |
| E4-AI-4 | Planning | Add MCP invocation ordering notes to Story 5.1 before development | Product + Architect | Story 5.1 names the ordering and non-goals before code changes |
| E4-AI-5 | Technical | Clean up stale story-number comments only when touching nearby code | Developer | Future patches update misleading historical labels opportunistically without unrelated churn |

## 6. Significant Discovery Check

No discovery invalidates Epic 5, but one constraint is important: Epic 4's retry policy is a Shell
EventStore adapter behavior, not an MCP tool policy. Epic 5 should build agent-facing command
admission, lifecycle subscription, fail-closed gates, and schema negotiation without assuming a new
agent retry loop.

## 7. Readiness Assessment

| Dimension | Status |
|---|---|
| Story completion | Ready: 5/5 Epic 4 stories done |
| Testing and quality | Ready with caveat: focused lanes and Release builds are green; exact local solution-level test command remains environment-sensitive |
| Deployment/release | Library/package surface changed through intentional contracts, options, generated snapshots, and tests; no service deployment applies |
| Stakeholder acceptance | Ready: no open escalations remain in FC-CNC, FC-AUTH, or FC-RETRY contracts |
| Technical health | Ready for Epic 5, with File List automation and stale story-comment cleanup still needing follow-through |

## 8. Documentation Verification And Updates

The following documentation was reviewed after the retrospective against current code, story records,
and contracts. Updates were applied only where a discrepancy or adopter-facing omission was verified.

| Document | Verification | Decision |
|---|---|---|
| `_bmad-output/project-docs/architecture.md` | Runtime composition omitted the now-implemented command safety order, FC-CNC gate, and EventStore pre-accept retry boundary. | Updated |
| `_bmad-output/project-docs/api-contracts.md` | API contract docs listed attributes and MCP tools but did not describe the FC-CNC/FC-AUTH/FC-RETRY runtime command contract now visible to adopters. | Updated |
| `_bmad-output/project-docs/component-inventory.md` | Service/options inventory omitted `CommandExecutionAdmissionGate`, command dispatch retry options, policy catalog options, and retry warning kind. | Updated |
| `_bmad-output/project-docs/data-models.md` | Data model docs omitted pending-command runtime records and the new command dispatch retry configuration fields. | Updated |
| `docs/skills/frontcomposer/domain/commands.md` | Agent-facing command guidance did not mention `[Destructive]`, `[RequiresPolicy]`, FC-CNC, or the pre-accept retry/non-goal boundaries. | Updated |
| `docs/skills/frontcomposer/security/tenant-and-policy-boundaries.md` | Security guidance was too sparse for the implemented fail-closed policy catalog and server-controlled identity rules. | Updated |
| `samples/Counter/Counter.Web/README.md` | Current auth note matches sample code; specimen policies are wired in `Program.cs` only when specimen routes are enabled. | No update |
| `tests/README.md` | Current lifecycle test wording already says six-state lifecycle after Epic 3. | No update |
| `_bmad-output/project-docs/deployment-guide.md` | Consuming-host and MCP setup instructions remain accurate. | No update |
| `README.md` | Only title and one-line description; no outdated Epic 4 command/configuration instructions. | No update |

## 9. Closure

Amelia (Developer): "Epic 4 is reviewed and ready to close. The command path now has destructive,
abandonment, authorization, one-at-a-time, and retry/degraded guardrails with contracts and tests."

Murat (Test Architect): "The biggest process gap is not runtime behavior; it is evidence hygiene.
File List reconciliation should become mechanical before Epic 5."

Paige (Technical Writer): "The doc audit is bounded. We updated only files where the live code and
contracts proved the published guidance was incomplete or stale."
