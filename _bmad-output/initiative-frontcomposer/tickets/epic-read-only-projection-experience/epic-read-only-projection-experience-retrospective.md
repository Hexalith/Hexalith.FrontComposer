---
title: "Epic 2 Retrospective - Read-Only Projection Experience"
epic: 2
epic_title: "Read-Only Projection Experience"
date: "2026-06-04"
facilitator: "Amelia (Developer)"
mode: "YOLO / autonomous"
status: "complete"
next_epic: 3
next_epic_title: "Command Authoring & Lifecycle"
---

# Team Retrospective - Epic 2: Read-Only Projection Experience

> **Run mode.** This retrospective was executed autonomously. No live user input was supplied; every
> observation and decision below was synthesized from `../../archive-v6/sprint-status.yaml`, the eight Epic 2 story
> files, the Epic 1 retrospective, `epics.md`, project documentation, contracts, and source/tests.

## 1. Epic Review

Amelia (Developer): "Administrator, sprint-status shows all eight Epic 2 stories are done, so I am
auto-confirming Epic 2 for this retrospective."

Alice (Product Owner): "The read-only MVP is complete from the story ledger: generated projection
views, navigation/home, filtering/status/empty states, expand-in-row detail, column prioritization,
live read-path refresh/reconnect, command palette discovery, and the FC-TBL contract."

Winston (Architect): "The significant architectural result is that FC-TBL is no longer an informal
DataGrid surface. Story 2.8 froze the public DataGrid namespace with a focused Shell baseline and a
package-boundary test."

### Delivery Summary

| Metric | Result |
|---|---|
| Stories completed | 8 / 8 |
| Retrospective status before this run | `optional` |
| Primary delivery | Complete read-only projection experience and confirmed FC-TBL table contract |
| Production incidents | None recorded |
| New generated snapshot drift | None except intentional Story 2.3 badge-column snapshot updates |
| Release build evidence | Every story recorded a clean Release build under TWAE |
| Test-lane caveat | Local solution-level VSTest remained socket-blocked in this sandbox; stories used xUnit v3 in-process fallback and CI remains the authoritative VSTest gate |

### What Went Well

1. **Confirm-and-pin worked as an Epic 2 delivery mode.** Stories 2.1, 2.2, 2.4, 2.5, 2.6, 2.7, and
   2.8 either made no production code changes or constrained the production surface tightly. The work
   strengthened existing behavior with named, durable pins instead of reworking stable components.

2. **The review loop caught false confidence.** Story 2.3 proved the strongest example: generated
   `[ProjectionBadge]` columns looked correct in source snapshots but failed at runtime because
   `PropertyColumn` could not accept child content. The fix moved badge columns to the renderable
   `TemplateColumn<T>` path and added a rendered-grid pin.

3. **Acceptance criteria were handled honestly.** Story 2.6 did not silently pass the "new item"
   indicator clause. The team verified the live nudge seam carries only projection type and tenant id,
   confirmed no row identity producer exists, and recorded a PO-accepted deferral to command lifecycle.

4. **FC-TBL became an owned public surface.** Story 2.8 added
   `src/Hexalith.FrontComposer.Shell/PublicAPI.FcTbl.Shipped.txt` and
   `FcTblPackageBoundaryTests`, closing the Story 1.0 spike's public-surface gap.

5. **Accessibility coverage moved from component-only to generated-grid paths.** Expand-in-row,
   filter-hidden announcements, palette combobox behavior, badge aria labels, and row-detail regions
   gained rendered or integration pins.

### Challenges And Growth Areas

1. **Record-keeping drift persisted.** Epic 1 AI-1 was not fully solved. Several Epic 2 reviews still
   had to reconcile File Lists and counts after QA automation added files. This improved, but it is
   still a workflow defect rather than a one-off story issue.

2. **Local solution-level VSTest remained blocked.** Story files repeatedly recorded
   `SocketException (13): Permission denied` before VSTest execution. The in-process fallback gave useful
   evidence, but it is not the same command as the project-context local rule.

3. **Legacy story-number references now conflict with current planning.** Several source/story notes
   refer to pending-command/new-item work as Story 5-5, while current sprint status defines Story 5-5
   as MCP schema-fingerprint negotiation and places command lifecycle in Epic 3. This is now documented
   in the FC-TBL contract follow-up language.

4. **Some Epic 1 escalations remain open.** FC-LYT, FC-A11Y, FC-L10N, and FC-DOC still carry
   escalated-owner status. Epic 2 could proceed because defaults are encoded and tested, but the
   owner decisions remain important.

## 2. Previous-Retro Follow-Through

| Epic 1 action | Epic 2 evidence | Status |
|---|---|---|
| AI-1: Fold File List/count reconciliation into QA automation | Review still corrected stale File Lists/counts in 2.1, 2.2, 2.5, 2.6, and 2.8 | In progress, not solved |
| AI-2: Add authoring-sentinel guard | Stories scanned for sentinels and found no committed leaks beyond quoted instruction text; no durable guard found | Partially addressed |
| AI-3: Drive escalated contracts to confirmed or explicit defaults | FC-TBL confirmed; FC-LYT/FC-A11Y/FC-L10N/FC-DOC remain escalated | Partially addressed |
| AI-4: Re-home the standing failure baseline | Baseline was consistently named and re-proved, but not burned down | Not addressed |
| AI-5: Fix stale `FrontComposerShell.HeaderEnd` XML doc | Source now describes default palette + settings actions correctly | Completed |
| AI-6: Close FC-DOC DataGrid + settings gaps | DataGrid page authored in this retrospective; settings remains a tracked gap | Partially completed |

## 3. Key Learnings

- **Rendered pins are necessary when generator output composes third-party components.** Source-string
  assertions alone missed the Story 2.3 `PropertyColumn`/`TemplateColumn` issue.
- **Deferral is acceptable only when it names the missing seam and owner.** Story 2.6 is a good
  pattern: the row-identity producer gap is explicit, PO-accepted, and tied to command lifecycle.
- **Focused package-boundary baselines are useful for narrow public surfaces.** Story 2.8 avoided a
  broad Shell freeze while still making FC-TBL intentional and test-enforced.
- **Current planning keys must override stale source comments.** Future story creation should use the
  current sprint-status keys for Epic 3 command lifecycle, even where older comments say Story 5-5.

## 4. Next Epic Preparation - Epic 3

Epic 3 covers command form generation, command density, FC-CMD identity/correlation, lifecycle UI,
EventStore status polling, and confirming/degraded budgets. Epic 2 leaves it with a strong read-only
foundation, but several dependencies need explicit handling.

### Dependencies From Epic 2

| Dependency | State | Preparation decision |
|---|---|---|
| Projection registry, nav, home, and palette discovery | Implemented and pinned | Reuse for command discovery; keep palette search scope distinct from in-grid search |
| DataGrid FC-TBL surface | Confirmed-stable and public-baselined | Treat as stable; do not reopen FC-TBL while building command lifecycle |
| Live projection nudge/reconnect path | Implemented and pinned | Use the shared pending-command resolver path; avoid adding per-row identity to the nudge seam |
| `FcNewItemIndicator` primitive | Component and state primitive stable; producer missing | Plan producer wiring in Epic 3 command lifecycle/status endpoint work |
| FC-CMD identity/correlation | Not yet confirmed | Story 3.3 is a gate for command lifecycle correctness |

### Critical Path

1. **Confirm FC-CMD identity/correlation before lifecycle UI depends on it.**
   Owner: Product/UX + command lifecycle owner.
   Success criteria: Story 3.3 records ULID shape, uniqueness scope, ownership, and reconciliation
   responsibility.

2. **Bind pending-command resolution to the EventStore status endpoint without inventing a second
   resolver path.**
   Owner: Developer + EventStore contract owner.
   Success criteria: Story 3.5 uses the shared pending-command outcome resolver and documented
   endpoint contract.

3. **Carry the new-item indicator producer into Epic 3 planning.**
   Owner: Command lifecycle owner.
   Success criteria: the command outcome path has enough `EntityKey`/`MessageId` context to call
   `INewItemIndicatorStateService.Add(...)`, or the follow-up explicitly narrows scope.

4. **Keep public API baseline rules visible.**
   Owner: Developer.
   Success criteria: future Shell FC-TBL changes update `PublicAPI.FcTbl.Shipped.txt` intentionally
   and keep `FcTblPackageBoundaryTests` green.

## 5. Action Items

| ID | Category | Action | Owner | Success criteria |
|---|---|---|---|---|
| E2-AI-1 | Process | Update QA/story automation so post-QA files and test counts are written back before review | QA automation maintainer | Next completed story has no review finding for stale File List/counts |
| E2-AI-2 | Process | Add a durable authoring-sentinel check for committed markdown/test files | Developer | A repo check fails on stray tool-call tags outside quoted examples |
| E2-AI-3 | Planning | Normalize pending-command/new-item follow-up references to current Epic 3 story keys | Product + Developer | New story files use Story 3.3/3.5 where appropriate, not stale Story 5-5 command-lifecycle wording |
| E2-AI-4 | Technical | Add Story 3.3 readiness notes for the FC-CMD identity/correlation decision | Architect + Developer | Story 3.3 starts with explicit dependencies from Story 2.6 and FC-TBL |
| E2-AI-5 | Documentation | Keep DataGrid docs and FC-DOC status aligned with FC-TBL confirmation | Technical Writer | DataGrid docs are published, FC-DOC no longer lists DataGrid as pending |

## 6. Significant Discovery Check

No discovery invalidates Epic 3. The main discovery is a planning alignment issue, not a technical
blocker: automatic row-level new-item marking belongs to command lifecycle because the live projection
nudge has no row identity. Epic 3 should explicitly absorb that dependency.

## 7. Readiness Assessment

| Dimension | Status |
|---|---|
| Story completion | Ready: 8/8 Epic 2 stories done |
| Testing and quality | Ready with caveat: story-focused pins and Release builds clean; local solution VSTest blocked by sandbox sockets |
| Deployment/release | Not applicable as a service; library/package surface changed only via intentional FC-TBL baseline |
| Stakeholder acceptance | Ready with caveat: PO accepted the Story 2.6 new-item deferral |
| Technical health | Ready for Epic 3, with record-keeping automation and planning-key cleanup still open |

## 8. Documentation Verification And Updates

The following documentation was reviewed after the retrospective against current code, story records,
and contracts. Proposed updates were applied only where a discrepancy was verified.

| Document | Verification | Decision |
|---|---|---|
| `docs/reference/components/index.md` | It still said the DataGrid surface was owed when FC-TBL became confirmed-stable. Story 2.8 confirmed FC-TBL and froze `PublicAPI.FcTbl.Shipped.txt`. | Updated to link the DataGrid page and leave only Settings as a tracked gap |
| `docs/reference/components/datagrid.md` | No published DataGrid component page existed, but FC-DOC and Story 2.8 require one after FC-TBL confirmation. Public baseline and source confirm the component list. | Created |
| `_bmad-output/contracts/fc-doc-component-documentation-2026-06-03.md` | Status map and confirmation section still treated DataGrid as deferred to Story 2.8. | Updated DataGrid to authored and added traceability to the FC-TBL contract |
| `_bmad-output/contracts/fc-tbl-table-api-contract-2026-06-04.md` | Open item follow-up referenced "Story 5-5 / Epic 3-5" despite current sprint-status assigning command lifecycle to Epic 3 and Story 5-5 to MCP schema negotiation. | Updated follow-up language to current Epic 3 story keys and documented the legacy reference mismatch |
| `_bmad-output/project-docs/development-guide.md` | Testing guidance mentioned only Testing-library `PublicAPI.Shipped.txt`; code now has the focused Shell FC-TBL baseline and `FcTblPackageBoundaryTests`. | Updated |
| `_bmad-output/project-context.md` | Agent rules mentioned only `PublicAPI.Shipped.txt`; code now has owned `PublicAPI*.Shipped.txt` baselines. | Updated |
| `_bmad-output/project-docs/architecture.md` | Runtime composition and DataGrid statements still match implementation at the architectural level; no FC-TBL-specific claim was wrong. | No update |
| `_bmad-output/project-docs/api-contracts.md` | Source-generator, MCP, CLI, and diagnostic contract content still matched code; FC-TBL is covered by the dedicated contract. | No update |
| `README.md` | Current content is only a title and one-line description; no outdated instructions or configuration claims. | No update |
| `_bmad-output/project-docs/deployment-guide.md` | Release/configuration guidance still matches the package-based product and three-call adopter setup. | No update |

## 9. Closure

Amelia (Developer): "Epic 2 is reviewed and ready to close. The read-only projection experience is
complete, FC-TBL is confirmed and documented, and Epic 3 has clear preparation gates."

Murat (Test Architect): "The quality posture is acceptable with one explicit caveat: CI remains the
authority for solution-level VSTest while this host blocks local VSTest sockets."

Paige (Technical Writer): "The DataGrid documentation gap from FC-DOC is now closed; Settings remains
the only component-page gap in that contract."
