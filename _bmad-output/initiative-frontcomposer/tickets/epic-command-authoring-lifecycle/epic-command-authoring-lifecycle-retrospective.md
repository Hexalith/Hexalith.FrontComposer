---
title: "Epic 3 Retrospective - Command Authoring & Lifecycle"
epic: 3
epic_title: "Command Authoring & Lifecycle"
date: "2026-06-04"
facilitator: "Amelia (Developer)"
mode: "YOLO / autonomous"
status: "complete"
next_epic: 4
next_epic_title: "Safe & Concurrent Command Execution"
---

# Team Retrospective - Epic 3: Command Authoring & Lifecycle

> **Run mode.** This retrospective was executed autonomously. No live user input was supplied; every
> observation and decision below was synthesized from `../../archive-v6/sprint-status.yaml`, the six Epic 3 story
> files, the Epic 2 retrospective, `epics.md`, project documentation, contracts, and source/tests.

## 1. Epic Review

Amelia (Developer): "Administrator, sprint-status shows all six Epic 3 stories are done, so I am
auto-confirming Epic 3 for this retrospective."

Alice (Product Owner): "The operator can now submit generated commands, see acknowledgement and
terminal lifecycle feedback, and rely on backend status polling rather than a null placeholder."

Winston (Architect): "The big result is that FC-CMD is no longer a loose set of assumptions. Message
identity, form correlation, EventStore status identity, and polling budgets are all written down and
pinned by tests."

### Delivery Summary

| Metric | Result |
|---|---|
| Stories completed | 6 / 6 |
| Retrospective status before this run | `optional` |
| Primary delivery | Generated command forms, FC-CMD identity/correlation, lifecycle UI, EventStore status binding, and command polling budgets |
| Production incidents | None recorded |
| New generated snapshot drift | Intentional command-form snapshots only |
| Release build evidence | Every implementation story recorded a clean Release build under TWAE |
| Test-lane caveat | Local solution-level VSTest remained environment-sensitive; stories used focused lanes and xUnit v3 in-process fallback where sockets or network restore blocked exact commands |

### What Went Well

1. **Contract-first command work reduced ambiguity.** Story 3.3 created the FC-CMD identity and
   correlation contract; Story 3.5 created the EventStore status endpoint contract; Story 3.6 created
   the budget contract. Later stories stopped reopening earlier decisions.

2. **The GUID escape hatch was removed.** Story 3.1 moved generated form correlation allocation to
   `IUlidFactory.NewUlid()`, and Story 3.3 removed the `UlidFactory` GUID fallback. Both `MessageId`
   and `CorrelationId` are now validated as canonical 26-character Crockford ULIDs in pending state.

3. **Lifecycle UI became visible and typed.** Story 3.4 surfaced `Acknowledged`, preserved editable
   rejected forms, carried typed rejection metadata, and kept rejection details plain-text bounded.

4. **Status polling now follows backend truth.** Story 3.5 replaced the EventStore-enabled
   `NullPendingCommandStatusQuery` path with `EventStorePendingCommandStatusQuery`, while preserving
   null behavior for base shell hosts.

5. **Command polling was decoupled from projection fallback cadence.** Story 3.6 moved command status
   polling to a scoped `TimeProvider` driver and kept `PendingCommandPollingCoordinator` as the single
   mutation boundary.

### Challenges And Growth Areas

1. **Documentation and File List drift repeated.** Every Epic 3 review except Story 3.6 recorded at
   least one File List or completion-note correction. This is the same workflow weakness called out in
   Epic 2.

2. **Environment-blocked test commands still add noise.** Multiple stories recorded socket, named-pipe,
   or network-audit blockers before the exact solution-level test command could run. Focused fallback
   evidence was useful, but the record now has inconsistent "VSTest blocked" versus "VSTest ran here"
   language depending on the reviewer environment.

3. **Story numbering drift remains in comments and legacy notes.** Some code comments still carry
   older story labels. They are not behaviorally wrong, but they make future archaeological work harder.

4. **Row-level new-item producer remains deliberately out of scope.** Epic 3 confirmed again that the
   current EventStore status response and projection nudge seams do not carry precise row identity for
   `FcNewItemIndicator` producer wiring.

## 2. Previous-Retro Follow-Through

| Epic 2 action | Epic 3 evidence | Status |
|---|---|---|
| E2-AI-1: update QA/story automation so post-QA files and counts are written back | File List corrections recurred in Stories 3.1, 3.2, 3.3, 3.4, and 3.6 | In progress, not solved |
| E2-AI-2: add durable authoring-sentinel check | No sentinel leak was found in Epic 3 story records, but no new durable guard was identified | Partially addressed |
| E2-AI-3: normalize pending-command/new-item references to current Epic 3 keys | Story 3.3 explicitly renumbered stale Story 5-5 references to Story 3.3/3.5/3.6; remaining stale comments are non-behavioral | Mostly completed |
| E2-AI-4: add Story 3.3 readiness notes for FC-CMD identity/correlation | Story 3.3 created the contract and removed the GUID fallback | Completed |
| E2-AI-5: keep DataGrid docs and FC-DOC aligned with FC-TBL | Not an Epic 3 surface; no new FC-TBL drift found | Completed for Epic 3 scope |

## 3. Key Learnings

- **Confirm-and-pin works when the brownfield implementation is mostly present.** Stories 3.1 and
  3.2 added high-value guardrails without production churn.
- **Identity contracts need failure behavior, not just happy-path shape.** Removing the GUID fallback
  mattered because a rare fallback path could silently violate every downstream ULID invariant.
- **Backend route names are not the same as frontend identity ownership.** EventStore names the route
  parameter `correlationId`, but FrontComposer correctly queries by pending `MessageId` because
  EventStore defaults command-status correlation to the submitted message ID.
- **A polling seam should schedule separately from the mutation boundary.** Story 3.6 kept driver
  timing separate from coordinator mutation, which made cadence, cap, expiry, and first-wins behavior
  testable.
- **Deferrals should name missing payload shape.** The new-item producer remains deferred because the
  current status/nudge payloads lack row identity, not because the team forgot the feature.

## 4. Next Epic Preparation - Epic 4

Epic 4 covers destructive confirmation, unsaved-form abandonment, one-at-a-time execution, policy-gated
authorization, and explicit retry/degraded handling.

### Dependencies From Epic 3

| Dependency | State | Preparation decision |
|---|---|---|
| Generated command artifact contract | Implemented and pinned | Treat seven non-page files plus optional `CommandPage` as the current generator contract |
| FC-CMD identity/correlation | Decided and pinned | Do not accept GUIDs or user-supplied framework identity fields in Epic 4 |
| Lifecycle wrapper and typed rejection UI | Implemented and pinned | Build destructive, abandonment, authorization, and retry surfaces on the existing lifecycle states |
| EventStore command-status endpoint | Confirm-stable and bound | Reuse `EventStorePendingCommandStatusQuery`; do not invent a second resolver path |
| Command polling budgets | Confirm-stable | Keep automatic client retry at `0` until Epic 4 explicitly owns retry policy |
| Row-level new-item producer | Still deferred | Do not scope it into Epic 4 unless a precise entity identity payload is added |

### Critical Path

1. **Define FC-CNC one-at-a-time behavior before implementing Story 4.3.**
   Owner: Product + Architect + Developer.
   Success criteria: queue/block fallback, batching deferral, and lifecycle interaction are explicit
   before code changes.

2. **Keep Epic 4 retry policy separate from Epic 3 polling expiry.**
   Owner: Developer + Test Architect.
   Success criteria: retries are user/command-policy decisions, while `NeedsReview` expiry remains a
   terminal command-status polling outcome.

3. **Verify authorization and destructive confirmation against the existing generated command
   wrapper.**
   Owner: Developer.
   Success criteria: `FcAuthorizedCommandRegion`, `[Destructive]`, and generated forms compose without
   bypassing lifecycle/pending registration order.

4. **Make File List reconciliation a review gate.**
   Owner: QA automation maintainer.
   Success criteria: the next completed story has no review finding for missing changed test/spec/doc
   files.

## 5. Action Items

| ID | Category | Action | Owner | Success criteria |
|---|---|---|---|---|
| E3-AI-1 | Process | Add an automated File List reconciliation check for story files | QA automation maintainer | Review does not need to auto-fix omitted changed files |
| E3-AI-2 | Documentation | Update brownfield docs that still describe command output, lifecycle, or polling using pre-Epic-3 wording | Technical Writer | Docs match the live code and the three FC-CMD contracts |
| E3-AI-3 | Planning | Add an FC-CNC decision note before Story 4.3 implementation | Product + Architect | One-at-a-time fallback is explicit and batching remains fast-follow unless intentionally changed |
| E3-AI-4 | Technical | Preserve `MessageId`-first resolution in all Epic 4 retry/concurrency work | Developer | New tests prove retry/concurrency flows do not resolve by ambiguous correlation-only matching |
| E3-AI-5 | Testing | Normalize test evidence language for socket/network-blocked local runs | Test Architect | Story records distinguish CI-authoritative VSTest from focused local fallback evidence consistently |

## 6. Significant Discovery Check

No discovery invalidates Epic 4, but one planning constraint is important: Epic 4's retry and
concurrency work must not reinterpret Epic 3 polling expiry as an automatic retry policy. Epic 3
sets automatic client retry to `0`; Epic 4 may add explicit retry behavior, but it must be designed as
a separate policy layered over the existing lifecycle and pending-command resolver.

## 7. Readiness Assessment

| Dimension | Status |
|---|---|
| Story completion | Ready: 6/6 Epic 3 stories done |
| Testing and quality | Ready with caveat: focused lanes and Release builds are green; exact local solution-level test command remains environment-sensitive |
| Deployment/release | Library/package surface changed through intentional contract and option updates; no service deployment applies |
| Stakeholder acceptance | Ready: no open escalations remain in the FC-CMD identity, status endpoint, or budget contracts |
| Technical health | Ready for Epic 4, with documentation alignment and story-record automation still needing follow-through |

## 8. Documentation Verification And Updates

The following documentation was reviewed after the retrospective against current code, story records,
and contracts. Updates were applied only where a discrepancy was verified.

| Document | Verification | Decision |
|---|---|---|
| `_bmad-output/project-docs/architecture.md` | Still described per-command output as `6-7` files and omitted EventStore status-query/polling-driver behavior now present in code. | Updated |
| `_bmad-output/project-docs/project-overview.md` | Identifier summary said ULIDs were for correlation IDs, while implementation requires ULIDs for both `MessageId` and `CorrelationId`. | Updated |
| `_bmad-output/project-docs/component-inventory.md` | Lifecycle and pending-command component/service summaries omitted `Acknowledged`, `NeedsReview`, typed rejection details, and the EventStore status-query/polling driver. | Updated |
| `_bmad-output/project-docs/data-models.md` | Communication records omitted `CommandRejectionDetails` and the command polling options added in Epic 3. | Updated |
| `docs/skills/frontcomposer/domain/commands.md` | Agent-facing command guidance did not mention ULID framework identity, derivable-field exclusion, or the current lifecycle/status contract. | Updated |
| `tests/README.md` | E2E guide still called lifecycle assertions "five-state" after Story 3.4 added visible `Acknowledged` assertions. | Updated |
| `_bmad-output/project-docs/api-contracts.md` | Already reflects seven non-page command files, optional `CommandPage`, density rule, typed rejection, and lifecycle MCP shape. | No update |
| `_bmad-output/project-docs/deployment-guide.md` | Package/release and consuming-host instructions remain accurate. | No update |
| `_bmad-output/project-docs/development-guide.md` | Test guidance remains accurate; no Epic 3-specific command/runtime claims were stale. | No update |
| `README.md` | Only title and one-line description; no outdated command/configuration instructions. | No update |

## 9. Closure

Amelia (Developer): "Epic 3 is reviewed and ready to close. The command authoring and lifecycle path
now has pinned identity, visible lifecycle feedback, backend status resolution, and explicit budgets."

Murat (Test Architect): "The remaining quality work is mostly process: reduce noisy story-record
drift and keep CI as the authoritative full-suite gate while local sandboxes vary."

Paige (Technical Writer): "The doc audit is concrete. We only update files where the current
implementation proves drift."
