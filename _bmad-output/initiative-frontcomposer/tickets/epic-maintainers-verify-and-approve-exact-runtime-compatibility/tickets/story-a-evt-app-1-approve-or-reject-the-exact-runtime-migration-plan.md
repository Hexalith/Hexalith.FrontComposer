---
title: "Story 16.3: Approve or Reject the Exact Runtime Migration"
type: "chore"
created: "2026-11-15"
status: "in-progress"
route: "dispatch"
story_id: "16.3"
story_key: "16-3-a-evt-app-1-approve-or-reject-the-exact-runtime-migration"
baseline_commit: "695d23149c56a6104e81d23a54116b4fb914df95"
review_loop_iteration: 1
g_3: "open"
context: ["{project-root}/_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md"]
ticket: 3
v6_source: "_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md"
baseline_revision: "695d23149c56a6104e81d23a54116b4fb914df95"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Obtain separate EventStore-maintainer, FrontComposer-maintainer and Release Owner approve/reject decisions for the accepted Story 16.1 tuple after authority, coordination and candidate lineage are resolved. Engineering acceptance, including D1, grants no migration approval.

## Boundaries & Constraints

Change only `_bmad-output/`. Preserve all tuple records and historical outcomes. Cite existing story/CI evidence; add no schema, validator, evidence workflow or bundle. Never move gitlinks, edit submodules, infer role equivalence, renew deadlines silently or transfer evidence/receipts to descendants. Record only actual human decisions, with signer, role, authority, UTC date, exact tuple, evidence and rationale.

## I/O & Edge-Case Matrix

| Condition | Required behavior |
|---|---|
| Original EventStore owner available | 16.2 not invoked; obtain that owner's decision |
| EventStore authority unavailable/proposed to move | Invoke 16.2 only then; Product, Architect and Release decisions precede substitution |
| Drift, expired window, missing authority or receipt | G-3 open; bounded owner disposition |
| Three valid approvals and all prerequisites met | Recognize only the exact approved tuple |
| Rejection | G-3 open; bounded corrective residual only if work is needed |

## Human decisions — 2026-11-15

The user's numbered answer confirms jpiquot separately in all five roles, selects the recommended amendment-request disposition and supplies approve for all three exact-C migration decisions. No ownership transfers. The actual statements are preserved below; their prerequisite validity remains blocked. This answers the original questions without approving an unwritten amendment.

## Approved planning and coordination answer — 2026-11-15

The user answered “1 approve, 2 jpiquot and confirm” to the concrete amendment and prospective coordination requests. This explicitly approves the linked amendment as Product Owner, Architect and Release Owner, names jpiquot as workspace automation owner, and confirms actual session/automation coordination. Record confirmation as of 2026-11-15T21:58:49Z; no earlier effective timestamp or individual roster was supplied. Use that receipt time for prospective effectiveness and the existing outer deadline 2026-11-16T17:27:10Z as the maximum end, subject to earlier decision, drift or urgent-fix termination. Treat this as the accountable owner's attestation; do not invent a historical global hold or independently observed acknowledgments.

Apply the amendment's exact-current-main gates, no automatic activation/transfer of earlier C decisions, terminal deadline and scope as written. No fresh attempt or release publication is authorized by this planning adoption. Keep Story16.3 in-progress and G-3 open until current-candidate operative approvals actually satisfy the requirements.

</frozen-after-approval>

## Exact proposed tuple

- FrontComposer: `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc`.
- EventStore source: `fdb59895975e86a1e234325a01237f259cdbd53b`.
- Builds: `73e60af8a1fcdf3f06726d5d1b6e1199cce778ee`.
- Catalog EventStore default: `5.1.0`; no root preset.

The [accepted record](story-i-evt-id-1-capture-the-current-eventstore-runtime-tuple-plan.md#tuple-record--2026-11-15-1) is preserved at baseline_commit above. [Primary Quality 43755163930, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/43755163930/attempts/1) tests exactly this tuple. Eight jobs, all four Gate 2c steps and all 27 Epic 9 steps succeed; provider 80/80, interactions 19/19, default tests 6,685/6,685. Primary browser passed on configured retry; no first-attempt claim.

Source lanes prove no NuGet runtime compatibility. D4 covers 35 source-consuming contexts/27 projects; standalone Parties controls select 4.2.0 versus inherited 5.1.0. Nonconsumer framework negotiation, launch globals and restored assets remain limits. CounterFixture standalone Release is invalid/excluded. BH2/BH3 and permanent concurrency regression coverage remain deferred. Full limitations and artifact expiry links stay in the accepted record and [decision preparation](../../../archive-v6/epic-16-context.md#prepared-owner-decisions--2026-11-15).

## Code Map

- `../../../archive-v6/epic-16-context.md` — authority sources, conditional 16.2 assessment and concrete disposition/decision requests.
- `story-i-evt-id-1-capture-the-current-eventstore-runtime-tuple-plan.md` — immutable evidence; leave untouched.
- `../../../deferred-work.md` and `../../../archive-v6/sprint-status.yaml` — append preparation pointers; keep G-3 open and approval stories pending.

## Tasks & Acceptance

**Execution:**

- [x] `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md` — mark approved and append the actual three-capacity planning receipt and owner coordination attestation; preserve the proposed wording as history.
- [x] `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md` — append the approved G-3/D-12 resolution with a receipt link, superseding prior pending-identity/amendment text only as of this decision.
- [x] `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` — append the approved EventStore Active-Identity resolution; preserve current-main guards and exact tuple distinctions.
- [x] `_bmad-output/initiative-frontcomposer/archive-v6/epics.md` — append the approved Epic16 disposition,16.2 not-invoked state and16.3 pending operative-receipt requirement.
- [x] `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze.md` — append the adopted amendment link, actual confirmation time and unchanged outer deadline.
- [x] `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md` — append the latest approved state after updating planning sources, so cached context includes all new facts and preserves historical sections.
- [x] `_bmad-output/initiative-frontcomposer/deferred-work.md` — append closure of identity/amendment/coordination questions and the exact remaining current-candidate blocker and accountable next action.
- [x] `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` — keep16.1 done,16.2 backlog with not-invoked annotation,16.3 in-progress, Epic16/G-3 open; update last_updated and preserve every unrelated YAML value/comment.
- [x] `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` — append actual planning/coordination decision and checks, reconcile these completed documentation tasks, and keep in-progress with the concrete operative-approval blocker.

**Acceptance Criteria:**

- Given the user's two numbered confirmations, when recorded, then jpiquot is explicitly named in each planning capacity and the additional automation-owner capacity; coordination is owner-attested as of receipt, never retroactively claimed.
- Given C approvals and current main R, when readiness is assessed, then no C approval becomes operative or transfers to R merely because the amendment is approved or coordination now exists; G-3 remains open.
- Given the approved amendment, when authoritative planning sources are read, then each points to its actual receipt and preserves exact-current-main release guards, the original deadline and prior records.
- Given the diff, when verified, then all changes stay under `_bmad-output/`, all Story16.1 bytes and historical planning text remain intact, and unrelated sprint YAML data is unchanged.

## Implementation Notes

At preparation, authority and all three decisions were pending. The user response below supersedes that preparation state: authority confirmed; 16.2 **not invoked**; three exact-C approve statements received but ineligible for G-3 while prerequisites remain unmet. The planning amendment remains proposed.

## Spec Change Log

## Review Triage Log

| Finding | Verdict and route | Verified evidence |
|---|---|---|
| BH-1 | low; rejected as spec-only/transient | The in-review frontmatter is the required temporary build review state; the adopted final state and sprint stay in-progress. Restore the final status after review; no approval/G-3 completion is claimed. |
| BH-2 | false; rejected | The nine checked items explicitly describe completed documentation adoption; the frozen decision and the concrete external-blocker section keep Story16.3 in-progress until independently valid current-candidate capture/receipts. The diff does not claim story completion. |
| BH-3 | false; rejected | Epic16 context's evidence policy explicitly interprets older record-digest/artifact-hash wording as the owning story/spec plus cited CI run, and forbids an added identity schema/validator/bundle. Exact C identities, accepted record and primary attempt are cited; a new digest requirement would contradict that active policy. |
| BH-4 | medium; patch completed | Provision4 still requires identifying all active sessions, but receipt text closes coordination questions despite no roster. Distinguish the accepted owner attestation from the remaining undocumented roster/acknowledgment prerequisite; do not invent names or request a new rule change. |
| BH-5 | medium; patch completed | The immutable candidate/record distinction and unchanged latest-main selector still create the documented record-descendant cycle. State this structural blocker explicitly alongside missing R capture/receipts, and make clear another capture alone is insufficient; retain the named terminal disposition instead of a retry loop. |
| BH-6 | medium; patch completed | The outer deadline cannot replace R's retained two-hour capture deadline. Read-only primary attempt1 jobs now establish all32 required steps successful, last20:57:29Z and capture deadline22:57:29Z on2026-11-15. Record time-only eligibility and all remaining prerequisites without authorizing recapture. |
| BH-7 | medium; patch completed | Unqualified decision can be read to include planning approval at hold start. Clarify that qualification-hold termination means the final migration disposition or named terminal blocker disposition, alongside drift/urgent fix/deadline; no earlier effective time or renewed window. |
| BH-8 | low; rejected as spec-only | The custom assertion stdin is not retained, so that particular ad hoc command is less reproducible. Existing story-validator and whitespace commands are fully specified; the improvement would edit this build's verification account, which this review excludes. No missing runtime behavior/test is alleged and no new evidence workflow is justified. |
| BH-9 | low; rejected as spec-only | The record describes this actual all-approve/current-candidate-blocked session. Existing Epic16 rejection criteria remain unchanged and allow a valid rejection with a bounded residual only when work is needed. A general future rejection-status addition would edit the build's frozen/spec wording; no current rejection or false completion is present. |
| BH-10 | low; patch completed | The supplied live observation is real but its date/source need precision. Parent GitHub main and C/R run reads completed by2026-11-15T21:59:14Z; cite those sources and time as supplied observation, and distinguish any later review-time read. |

All three review layers ran after implementation. Edge Case Hunter returned no findings; Verification Gap returned no gaps. Five independent documentation corrections remain (BH-4/5/6/7/10); none changes approved requirements or authorizes a new attempt.

## File List

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`

- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md`

- `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md`
- `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epics.md`
- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze.md`

## Verification

Run existing story-artifact validation, whitespace/scope checks, and byte comparisons against baseline for all Story 16.1 content. Read GitHub main and primary attempt metadata again before any receipt. No runtime change or new test/evidence workflow.

### Preparation checks — 2026-11-15

`run-with-temp python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` passed; `git diff --check` passed. Read-only assertions passed: entire Story 16.1 byte-identical, earlier context/ledger/sprint text preserved, sprint YAML data unchanged, four-file scope/CRLF/local links valid. This validates preparation only.

## Human response and incident disposition — 2026-11-15

**Recorded at 2026-11-15T21:49:02Z.** The requesting user answered the three numbered requests: “1 jpiquot for all; 2 do recommended; 3 approve.”

1. **Current authority confirmed:** Jérôme Piquot (`jpiquot`/Administrator) is confirmed separately as EventStore maintainer, FrontComposer maintainer, Release Owner, Product Owner and Architect, including the requested EventStore availability/remit. This is explicit current confirmation alongside the historical authority sources, not inferred role equivalence.
2. **Story 16.2: not invoked.** The original EventStore authority is available; no duty or approval authority transfers.
3. **Release Owner with Architect disposition:** request the recommended explicit planning amendment for the tested-C/capture-R latest-main conflict and unmet repository-wide coordination. This records the named selected disposition before incident due `2026-11-15T21:49:35Z`; it does not adopt an amendment, establish global coordination or renew the original outer deadline `2026-11-16T17:27:10Z`.
4. **Migration answer received:** “approve” is directed to the three prepared EventStore/FrontComposer/Release decisions for the exact proposed tuple and cited evidence. Preserve the actual answer, but do not treat it as an operative exact-tuple approval receipt while lineage and coordination prerequisites are unresolved. The three role-specific approval statements will be recorded with that limitation; no descendant inherits them.

G-3 remains open pending the concrete amendment decision and satisfaction of its applicable prerequisites. Story 16.1 and every Tuple Record remain unchanged.

## Migration decisions received — 2026-11-15

**Signer:** Jérôme Piquot (jpiquot/Administrator). **Authority source:** explicit current five-role confirmation in the user's numbered response, supported by the separate historical grants cited in Epic 16 context. **Recorded at:** 2026-11-15T21:49:02Z. **Decision date:** 2026-11-15; no separate authoring timestamp was supplied.

All three statements below refer only to the exact tuple in this spec: FrontComposer `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc`, EventStore `fdb59895975e86a1e234325a01237f259cdbd53b`, Builds `73e60af8a1fcdf3f06726d5d1b6e1199cce778ee`, catalog version `5.1.0`. They cite the accepted 16.1 record, primary Quality43755163930 attempt1 and the disclosed limits above; they do not approve any descendant.

| Separately confirmed capacity | Actual answer to the prepared decision | Prerequisite validity |
|---|---|---|
| EventStore maintainer — jpiquot | Approve | Received; not operative for G-3 |
| FrontComposer maintainer — jpiquot | Approve | Received; not operative for G-3 |
| Release Owner — jpiquot | Approve | Received; not operative for G-3 |

The rationale/evidence scope presented for these decisions is the accepted live-provider/AppHost capture with the stated source/package, D4, retry and deferred-behavior limits. No additional rationale, waiver, rejection or missing runtime evidence is invented from “approve.” This is the durable record of the actual human answer, not a claim that the missing coordination and lineage prerequisites were met.

**G-3: open. Operative migration approval: not claimed.** No automatic later activation, backdated prerequisite satisfaction or receipt transfer is permitted. The [requested planning amendment](../../../sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md) is concrete and proposed; the earlier amendment-request decision is not its adoption.

### Response verification — 2026-11-15

After recording the human response and preparing the amendment, the existing `run-with-temp python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` and `git diff --check` both pass. Read-only assertions pass for Story16.1 byte preservation, append-only baseline history, unchanged sprint YAML data, five-file `_bmad-output/` scope, CRLF/local links, three separately named received approve statements and proposed/draft/open gate states. No current-main release readiness is claimed.

## Authorized adoption handoff — 2026-11-15

The latest user response is “1 approve, 2 jpiquot and confirm.” Planning and coordination questions are answered; apply the concrete approved amendment now without another confirmation. Its full text is in the File List. All three named planning roles approve; the additional automation-owner identity and coordination are explicitly confirmed. Receipt time is 2026-11-15T21:58:49Z. Preserve the earlier received C migration decisions and their original prerequisite assessment.

Verified live just before implementation: main/local HEAD remain R `695d23149c56a6104e81d23a54116b4fb914df95`; C's primary Quality43755163930 attempt1 and R's independent Quality43759663406 attempt1 both succeed. No new R capture or R owner decision exists. The original outer deadline remains `2026-11-16T17:27:10Z`; the incident disposition was already timely recorded at `2026-11-15T21:49:02Z`.

Do not dispatch workflows, recapture R, renew a window, stage, commit, push, contact anyone, suspend automation, edit submodules or move gitlinks. No remote operation is needed. Use `run-with-temp` for disposable verification. Validate the completed records with the existing story-artifact validator and `git diff --check`; compare Story16.1's entire file SHA-256 to `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`, preserve baseline planning/ledger/context bytes by appending only, and check sprint YAML semantic changes are restricted to16.3 status and last_updated. Record actual passed checks, not planned results. No runtime code changed, so do not add tests for this documentation work.

Unfulfilled external acceptance is not an Open Question or reason to ask again: R (or any different proposed release candidate) needs its own independent exact 16.1 capture and valid named decisions within an authorized window. The Release Owner/Architect owns that bounded next action or a terminal blocker disposition by the original deadline. This authorized build only adopts the plan and records actual answers; keep16.3 in-progress and G-3 open. All prior tuple records and source/property/runtime/browser/deferred-work limits remain unchanged.

## Planning adoption and operative-approval blocker — 2026-11-15

The [actual planning receipt](../../../sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#planning-approval-receipt--2026-11-15) records the supplied “1 approve, 2 jpiquot and confirm” answer at `2026-11-15T21:58:49Z`, separately naming jpiquot as approving Product Owner, Architect and Release Owner. The earlier five-role confirmation remains the authority source; the latest answer additionally and explicitly identifies jpiquot as workspace automation owner. The proposal is approved, its exact proposed wording remains history, and all four authoritative planning sources now link the adopted resolution and receipt. The cached context, ledger and sprint annotations reflect that state.

The actual coordination confirmation is recorded as an accountable-owner attestation, prospectively effective from receipt `2026-11-15T21:58:49Z` to no later than original outer deadline `2026-11-16T17:27:10Z`, ending earlier on decision, drift or urgent fix. No earlier effective time, individual roster or independently observed acknowledgments were supplied. No historical global hold or retrospective satisfaction of C's prerequisites is claimed. The earlier timely incident disposition at `2026-11-15T21:49:02Z` remains separate from this later amendment adoption.

The three exact-C migration approve statements and their original prerequisite assessment remain untouched. Amendment adoption and subsequent coordination never activate, backdate or transfer them. C `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc` remains distinct from record/main R `695d23149c56a6104e81d23a54116b4fb914df95`; EventStore `fdb59895975e86a1e234325a01237f259cdbd53b`, Builds `73e60af8a1fcdf3f06726d5d1b6e1199cce778ee` and catalog `5.1.0` remain as captured. The supplied pre-implementation live observation reports C Quality43755163930 attempt1 and R Quality43759663406 attempt1 successful. No fresh remote check, R capture or R decision is asserted here.

**Concrete external blocker:** R or another proposed current release candidate lacks its own independent exact four-part 16.1 capture and valid named operative migration decisions within an authorized window. Current-candidate readiness still requires passing same-attempt live lanes and overall Quality, all three valid receipts, exact-current-main release comparison, successful push CI/Quality and the protected-credential current-main recheck. Record/receipt descendants have no documentation exemption. jpiquot as Release Owner, with Architect involvement, owns satisfied readiness or a terminal concrete blocker/next-action disposition by `2026-11-16T17:27:10Z`. If the attempt cannot finish by then, end it with G-3 open; any fresh attempt needs a separately explicit named schedule of at most 24 hours and its own evidence and decisions. This adoption authorizes no recapture, workflow dispatch, fresh attempt or publication and creates no automatic retry loop.

The nine authorized documentation tasks are complete. Story 16.1 remains done; 16.2 remains backlog with **not invoked** annotation; this spec and sprint Story 16.3 remain **in-progress**; **Epic 16 / G-3 remain open**. Unfulfilled external acceptance is not an unanswered planning question. Runtime code, release configuration, dependencies, gitlinks, submodules and all earlier evidence/limitations remain unchanged.


### Adoption verification — 2026-11-15

Verified at `2026-11-15T22:07:07Z` after the nine documentation updates:

- `run-with-temp python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` — passed: “Story artifact validation passed.”
- `git diff --check` — passed with no whitespace errors.
- `run-with-temp python3 -` read-only assertions — passed: exactly the nine File List paths changed and all are under `_bmad-output/`; original working-tree prefixes are preserved except the authorized proposal status, completed task markers and `last_updated`; all tracked baseline planning/context/ledger text remains an append-only prefix; CRLF/final newlines and all newly added local links/anchors are valid. The checker handles duplicate Markdown heading suffixes in the unchanged 16.1 record.
- Entire Story 16.1 SHA-256 — `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`, matching the supplied expected bytes; its normalized content also equals baseline commit `695d23149c56a6104e81d23a54116b4fb914df95`.
- Parsed sprint YAML compared with that baseline — all semantic data is identical after excluding only Story 16.3 status and `last_updated`; 16.1 done, 16.2 backlog, 16.3 in-progress and Epic 16 in-progress are explicitly checked. Earlier unrelated comments remain byte-preserved; the new comments record 16.2 not invoked and G-3 open.
- Receipt/state assertions — passed for three separately named Product/Architect/Release approve decisions, the additional named automation-owner attestation and exact prospective/maximum-end timestamps, nonoperative/nontransferring C decisions, approved proposal, nine checked documentation tasks and in-progress/open story/gate states. The spec's frozen block and all earlier human-response/tuple evidence remain preserved.

No runtime code or tests were added or changed. No new runtime evidence, current-main observation or operative migration approval is claimed by these documentation checks.

### Adoption implementation change log — 2026-11-15

Applied the already approved concrete amendment and owner coordination answer to its receipt, the four authoritative planning sources and the three tracking/context records; reconciled this spec's nine documentation tasks and recorded passed checks. Preserved all historical text and kept the remaining current-candidate capture/receipt requirement external, bounded and owned. Story 16.3 intentionally remains in-progress with G-3 open.


### Review-time cadence observation — 2026-11-15

At `2026-11-15T22:13:43Z`, parent read-only GitHub branch metadata still reports main R `695d23149c56a6104e81d23a54116b4fb914df95`. [R Quality43759663406 attempt1 jobs](https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/actions/runs/43759663406/attempts/1/jobs?per_page=100) report all eight jobs and all32 required catalog/Gate2c/Epic9 steps successful. Last required completion is `2026-11-15T20:57:29Z`; the retained two-hour capture rule yields **`2026-11-15T22:57:29Z`**. At observation this time condition is unexpired. No R capture, owner decision, historic coordination or structural-lineage resolution is supplied by those metadata reads. Outer deadline `2026-11-16T17:27:10Z` cannot extend R's capture cadence and no recapture is authorized here.

The earlier supplied pre-implementation observation came from the parent's read-only GitHub main branch and C/R workflow-run queries completed by `2026-11-15T21:59:14Z`; it was not a fresh implementation-agent check. The review-time read above is separately dated and creates no new tuple record.

### Review clarification of coordination, lineage and cadence — 2026-11-15

The [review clarifications](../../../sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#review-clarifications--2026-11-15) preserve the approved rule and earlier records. Accept jpiquot's resolved automation-owner identity and coordination attestation from `2026-11-15T21:58:49Z`; provision 4's active-session roster/acknowledgments remain undocumented and required. Hold-ending “decision” means final migration disposition or named terminal blocker disposition, with drift, urgent fix or original deadline `2026-11-16T17:27:10Z` also ending it; the planning approval at hold start does not end it.

The structural record-descendant/current-main cycle remains blocked: committing another capture/receipt advances main, so another capture alone is insufficient. jpiquot as Release Owner with Architect must bound its resolution under unchanged exact-current-main/evidence/receipt and release guards, or record a terminal blocker and next action by that outer deadline. The supplied parent GitHub main and C/R run queries completed by `2026-11-15T21:59:14Z`; separate parent review metadata at `2026-11-15T22:13:43Z` reports R's last required success `2026-11-15T20:57:29Z` and capture deadline **`2026-11-15T22:57:29Z`**. This establishes time-only eligibility at that observation, without capture/receipt transfer, deadline extension, recapture, retry or new-attempt authorization. No new remote check is made. **16.3 remains in-progress; G-3 remains open**, with 16.1 done and 16.2 not invoked/backlog.

### Review completion — 2026-11-15

All three independent layers returned. Each of ten Blind Hunter findings has an individual verdict above; Edge Case Hunter and Verification Gap returned no findings. The five retained documentation corrections were applied as append-only clarifications across the adopted receipt and authoritative/tracking records, then read by the parent. No unrelated technical work was deferred by this review. Existing external acceptance remains open: undocumented active-session roster/acknowledgments, structural record-descendant/current-main lineage, and independent current-candidate capture/operative receipts within the applicable cadence.

The authorized documentation adoption is complete. Keep Story16.3 in-progress and G-3 open as explicitly required by the approved amendment; do not mark the approval story done from completion of documentation tasks. No commit, staging, push or new attempt is part of this bounded handoff.

## Authorized lineage-procedure preparation — 2026-11-15

The latest user authorizes preparation of one executable resolution from the approved amendment, with all changes confined to `_bmad-output/`. This continuation supersedes the earlier adoption-only handoff for this preparation. Do not execute Git mutations, create branches, stage, commit, push, move gitlinks, edit submodules, dispatch any workflow, contact other sessions or suspend automation. Do not capture a new tuple or fabricate owner decisions. Present the concrete result before requesting a new decision or Git authorization. Preserve this entire spec's frozen block, earlier sections and all Story 16.1 bytes. Keep 16.3 in-progress and G-3 open; 16.2 remains not invoked/backlog. Preserve existing baseline_commit.

### Investigation supplied to the preparation

- ListAgents before edits returned only `/root` running. Initial UTC was `2026-11-15T22:52:36Z`; a later check was `2026-11-15T22:55:29Z`. R's capture deadline is `2026-11-15T22:57:29Z`; the original outer deadline is `2026-11-16T17:27:10Z`. Recheck at completion, explicitly record expiry, and renew neither. C's timely historical capture remains valid history, but its capture deadline `2026-11-15T22:12:06Z` has passed; its three earlier decisions remain nonoperative.
- Read-only GitHub `branches/main` now reports M `b34be9245443d21b72a6076cf205bbbc8a8c521f`, committed `2026-11-15T22:50:16Z`, parent R `695d23149c56a6104e81d23a54116b4fb914df95`. Local main/HEAD matches M. The R-to-M diff contains exactly the nine adopted planning/tracking documents; it changes no runtime or selection, which establishes provenance, never exact tuple equivalence. Git ls-tree at M selects EventStore `fdb59895975e86a1e234325a01237f259cdbd53b` and Builds `73e60af8a1fcdf3f06726d5d1b6e1199cce778ee`; committed root Directory.Packages.props has no version preset. Read the catalog with `git -C references/Hexalith.Builds show 73e60af8a1fcdf3f06726d5d1b6e1199cce778ee:Props/Directory.Packages.props` before asserting default 5.1.0 (SDK42 opt-in 4.2.0).
- GitHub actions/runs filtered to M reports push Quality `43771512600` attempt 1, CI `43771512961` attempt 1 and CodeQL `43771512909` attempt 1 in progress; Commitlint `43771512934` succeeds. R Quality `43759663406` attempt 1 independently remains completed/success. These are observations only. M has no passing capture, owner receipts or authorized successor schedule. Existing running workflows may be inspected; authorize no fresh run or retry. Never substitute C/R counts or D4 evaluations for new M evidence.
- App-server list_threads(limit=50) returns a truncated inventory; larger requested limits are rejected (allowed 1..50). Read_thread durable histories identify active root tasks: `01a1e169-527e-7800-bc63-aa56bca0b1eb` current FrontComposer preparation; `01a1e168-75f4-7622-9375-12711a59770e` Platform story 2.13, cwd `/home/administrator/projects/hexalith/platform`; `01a1e167-e67f-7531-a363-f05996b13707` EventStore story 9.2, cwd `/home/administrator/projects/hexalith/eventstore`; `01a1e0fb-4a58-7aa1-9713-5a3857c2dbac` Parties deferred work with prior push authorization, cwd `/home/administrator/projects/hexalith/parties`; `01a1e033-c7ef-77f2-9d9c-8549e82613ba` Tenants synchronization, cwd `/home/administrator/projects/hexalith/tenants`; `01a1e131-7d55-75e3-b289-496fca71c5bd` Projects story 6.6, cwd `/home/administrator/projects/hexalith/projects`; `01a1e038-b2f9-7831-9b9d-be983eedb85e` Agents synchronization/release, cwd `/home/administrator/projects/hexalith/agents`. These sibling tasks are possible coordination contacts, not proven writers to this checkout. Durable read_thread of prior FrontComposer task `01a1e0f8-9c56-7eb2-a9e4-7d1eb7b2b386` confirms the approved amendment handoff and unresolved roster. Recent inspected turns contain no individual Epic16 hold acknowledgment. ListThreads is not proof of all hosts, processes, descendants or automation. Do not invent acknowledgment or presume sibling work must stop. Existing jpiquot authority and coordination attestation are settled; only coverage of actual FrontComposer-main writers, their dated acknowledgments, automation identities/scope, and effective candidate-specific hold continuity remain missing. The M drift must be considered against the earlier hold's drift termination, never silently continued or backdated.
- Relevant planning controls read: approved six-provision amendment and clarifications; qualification proposal cadence; PRD evidence storage and G-3/D-12; architecture Active-Identity; Epic16 story criteria. They require owning story/spec records plus CI, separate candidate and provenance identities, exact candidate approvals, coordinated qualification and deadline; no examined provision requires those records to land on main before decision. Same-repository owning specs on a separate ref are a plausible implementation, not an external evidence store or identity exemption. State this as a reasoned interpretation and verify it, without asserting owner selection or execution.
- Actual release controls read: `.github/workflows/release.yml` authenticates dispatch ref `refs/heads/main`, exact live main and successful exact-SHA push CI/Quality; validates AD-13 handoff/package boundary and rechecks current main before protected credentials. `eng/release_contract.py:select_exact_ci_run` / `select_release_prerequisites` enforce these identities. `.github/workflows/release-publish.yml` checks out github.sha and prepares caller-owned release; `.releaserc.json` permits only main. No G-3 receipt or alternate-record-ref parser was found in the examined release code; acceptance of receipt provenance requires explicit human release review, not an invented workflow input. Keep all unrelated release gates. No workflow may execute from the record ref.

### Preparation tasks and acceptance

- [ ] Create `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/legacy-evidence/epic-16-lineage-procedure-2026-11-15.md`: one conditional, executable M procedure, with exact candidate tuple, same-repository proposed record ref `refs/heads/docs/epic-16-b34be924-records`, owning 16.1 capture and 16.3 receipt paths, immutable commit permalink discovery, evidence IDs/attempts, capture/approval ordering, coordination coverage and acknowledgments, timestamps/deadlines, strict stop rules and bounded owner disposition. Records stay off main through release; do not merge them back before the candidate is consumed. Explain why another main capture restarts the cycle and why C/R cannot be selected now. No Git mutations or evidence capture during preparation. Any future ref, commit or push needs separate explicit Git authorization; use the pinned commitlint and repository rules then, without inventing a commit message here. Candidate-specific scheduling/coordination must be explicitly resolved before execution; an already-running green run does not authorize a fresh attempt. If current M evidence cannot be admitted without a prospective authorized window, record that blocker and stop rather than reinterpret the existing schedule.
- [ ] Append a preparation result and procedure link to this spec, the deferred ledger and epic context; append only to historical text. Add a current comment to sprint tracking without changing semantic states or unrelated data. Do not modify authoritative planning documents or claim a new amendment is approved. Do not edit Story16.1.
- [ ] Validate existing story artifact checks and whitespace/scope/CRLF/local links; preserve Story16.1 SHA-256 `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`, all frozen and prior bytes, unchanged gitlinks, main and index. Run the narrow existing release-contract tests for successful exact-source CI/Quality, malformed/duplicate evidence, stale main, dispatch/workflow checks under run-with-temp; record actual outcomes. Do not write new tests for this preparation.

Given unchanged exact-main selection, when records are stored only on a separate same-repository ref, then candidate M remains M and each receipt cites its own immutable record commit plus M's independent evidence; record commit SHA is never used as runtime identity. Given missing roster, schedule, green M evidence, capture or receipts, when this procedure is assessed now, then it remains prepared/conditional with Story16.3 in-progress and G-3 open. Given expiry or drift, when execution is considered, then the attempt stops with a bounded jpiquot Release Owner/Architect disposition due no later than the original outer deadline; no deadline extension, automatic retry or decision is fabricated.


## Lineage-procedure preparation result — 2026-11-15

Prepared [one conditional M procedure](../legacy-evidence/epic-16-lineage-procedure-2026-11-15.md) under the latest bounded instruction. It proposes the same-repository `refs/heads/docs/epic-16-b34be924-records` for owning 16.1/16.3 records, immutable capture/receipt permalink discovery and human release review while main remains M `b34be9245443d21b72a6076cf205bbbc8a8c521f`. This is a reasoned implementation for owner review of the already approved amendment, not a new adopted amendment or a workflow input. Another record commit on main restarts the lineage cycle. No future branch, commit, push, capture, coordination contact, workflow run or release is authorized by preparing this document.

The implementation agent's read-only main/run checks completed by `2026-11-15T22:57:50Z`: main remains M; Quality43771512600 attempt1 and CI43771512961 attempt1 remain in progress. Exact M tree/catalog reads confirm EventStore `fdb59895975e86a1e234325a01237f259cdbd53b`, Builds `73e60af8a1fcdf3f06726d5d1b6e1199cce778ee` and empty-property default `5.1.0`, preserving SDK42 opt-in `4.2.0`. No M runtime capture, green-run claim, copied C/R counts, D4 evaluation or migration decision is added.

R's capture deadline **`2026-11-15T22:57:29Z` has expired**, checked at22:57:50Z and separately by the parent at22:57:55Z, with no new capture. C's timely accepted record remains historical and its22:12:06Z capture deadline is past; its earlier decisions remain nonoperative. M's22:50:16Z drift ends reliance on the earlier attested hold. Complete actual FrontComposer-main writer/automation coverage and dated acknowledgments, M-specific scheduling/hold continuity and admissibility of the already-running evidence remain unestablished. If current M evidence cannot be admitted without a prospective authorized window, stop rather than reinterpret the prior schedule. A green run or off-main storage/Git permission does not authorize qualification or a fresh attempt.

jpiquot as Release Owner with Architect involvement owns the actual bounded disposition no later than unchanged **`2026-11-16T17:27:10Z`**: satisfied readiness or the concrete remaining blocker and next owner action. This preparation supplies no decision, renewal, automatic retry or publication. **16.1 done;16.2 not invoked/backlog;16.3 in-progress; Epic16/G-3 open.** Historical text, frozen intent, all16.1 bytes and all prior evidence/limits remain intact.

### File List

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/legacy-evidence/epic-16-lineage-procedure-2026-11-15.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`


### Completion observation and disposition target — 2026-11-15

At the implementation agent's read-only GitHub checks completed by **2026-11-15T23:01:52Z**, main remains M, M CI43771512961 attempt1 succeeds, and M Quality43771512600 attempt1 remains in progress. R's22:57:29Z capture deadline is expired; C's timely accepted capture remains valid historical evidence. Neither deadline is renewed and no M capture is made. The original outer cap2026-11-16T17:27:10Z remains time-unexpired at this observation.

The original incident disposition was already met at21:49:02Z. M drift at22:50:16Z separately engages the retained four-working-hour owner rule; no working calendar is supplied. The procedure recommends **2026-11-16T02:50:16Z** as a conservative four-elapsed-hour owner-action target, bounded by the unchanged outer cap, strictly as a preparation recommendation. It creates no adopted calendar, renewed allowance, schedule, owner receipt or execution permission. jpiquot as Release Owner with Architect involvement must record the actual disposition.


## Tasks — lineage-procedure preparation result

These completion entries reconcile the latest preparation checklist without editing its preserved original bytes. They complete preparation only; no operative approval acceptance is claimed.

- [x] Created `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/legacy-evidence/epic-16-lineage-procedure-2026-11-15.md`: conditional exact-M procedure with proposed off-main record ref, owning paths, immutable permalink discovery, admission/coordination/ordering/deadlines, unchanged release controls and bounded stop/disposition rules.
- [x] Appended preparation results and the procedure link to this spec, `_bmad-output/initiative-frontcomposer/deferred-work.md` and `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md`; added comments only to `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`; preserved prior bytes, authoritative planning and Story16.1.
- [x] Ran existing narrow release-contract tests (9 passed), story-artifact validation and whitespace checks. No new tests, schema, validator, evidence bundle or workflow were written. Detailed preservation/scope results follow after their actual verification.

### Preparation verification — 2026-11-15

The exact narrow existing release-contract command was:

```bash
run-with-temp env PYTHONDONTWRITEBYTECODE=1 PYTHONPATH=tests/eng python3 -m unittest -v \
  test_release_contract.ReleaseContractTests.test_selects_one_successful_exact_source_push_ci \
  test_release_contract.ReleaseContractTests.test_unsuccessful_runs_do_not_make_one_success_ambiguous \
  test_release_contract.ReleaseContractTests.test_release_requires_and_records_exact_quality_success \
  test_release_contract.ReleaseContractTests.test_quality_duplicate_success_pagination_and_malformed_data_fail \
  test_release_contract.ReleaseContractTests.test_select_ci_cli_requires_quality_and_never_writes_failed_selection \
  test_release_contract.ReleaseContractTests.test_dispatch_rejects_zero_sha_and_accepts_safe_integer_boundary \
  test_release_contract.ReleaseContractTests.test_checked_in_workflow_checks_quality_before_emitting_candidate \
  test_release_contract.ReleaseContractTests.test_rejects_stale_main_missing_or_failed_ci_and_malformed_api \
  test_release_contract.ReleaseContractTests.test_release_planner_and_workflow_keep_planning_tokenless_and_read_only
```

Result: **9 tests passed, 0 failures/errors/skips**. This covers exact-source push CI and Quality, unsuccessful versus duplicate successes, malformed/paginated evidence, CLI refusal without Quality, dispatch identity, stale main and the actual checked-in workflow's candidate-emission ordering/tokenless planning. It is synthetic/local control verification and proves no live M runtime or owner approval.

`run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md` passed: “Story artifact validation passed.” `git diff --check` passed. Entire unchanged Story16.1 SHA-256 is `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`, matching the supplied expected bytes.


Final read-only preservation assertions passed under `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -`: exactly five changed/untracked preparation paths, all under `_bmad-output/`; all four pre-implementation file prefixes byte-preserved (including this spec's frozen and prior sections); Story16.1 hash exactly as above; sprint YAML semantics identical to HEAD; HEAD/main still M; index bytes and entries, including every gitlink, unchanged; all new text CRLF with final newlines; eight new relative Markdown links/anchors resolved. The initial custom checker had an escaping error in its newline assertion; correcting the disposable checker produced the stated passing result without changing preserved content. No new checker or test file was saved.

All three latest preparation tasks are complete. The procedure remains conditional and all actual admission/coordination, capture, owner-decision and execution blockers remain explicit. No Git mutation, submodule change, workflow dispatch, capture, contact, automation suspension, new owner receipt or authoritative planning edit occurred. Story16.3 intentionally remains in-progress with G-3 open.


## Review Triage Log

### Lineage-procedure preparation — 2026-11-15

All three review layers returned before triage. Blind Hunter's floor was 10 and it supplied 11 findings; Edge Case Hunter returned no findings and Verification Gap reported no gaps. Each finding is assessed below before grouping. This review does not change the in-progress story state, the approved amendment or any earlier record.

| Finding | Verdict and route | Verified evidence |
|---|---|---|
| LP-BH-1 | medium; patch | The live branch response supplies 22:50:16Z as M's committer timestamp, not push time. Main M was freshly observed by 22:53:23Z; push-run creation is 22:50:30Z. Correct the procedure and new tracking summaries; retain 02:50:16Z only as an explicitly proposed conservative handling target, not a derived observed-drift deadline. |
| LP-BH-2 | medium; patch | The new procedure guarantees reachability only through consumption and leaves subsequent retention unspecified. Durable owning records must remain reachable after consumption too; require retention until any separately authorized preservation disposition has verified another durable same-repository reference. |
| LP-BH-3 | low; patch | The approved hold ends at final disposition, while the procedure discusses later release. Explicitly end that qualification hold without extending it; later release requires separate authorization/coordination and exact-main rechecks, and drift preserves M as history. |
| LP-BH-4 | medium; patch | Step 6 recognizes an eventual exact-M outcome but omits the off-main tracking destination. Name the owning spec, context, deferred ledger and sprint as record-ref-only terminal records; main remains unchanged, and current preparation remains open. |
| LP-BH-5 | low; patch | PRD section 0.1 and G-8 retain the adopted production halt and open publication-safety work. The procedure already preserves other gates, so it grants no unsafe publication, but name this concrete halt and explain that any implementation commit advancing main requires a different candidate's evidence/decisions. |
| LP-BH-6 | medium; patch | Admission/schedule/acknowledgments are required before steps whose Git storage is not created until step 3. Specify retrievable, dated owner messages in the existing decision conversation as bootstrap sources, then the exact owning-spec section on the authorized record ref before capture; absent sources remain blocking. |
| LP-BH-7 | medium; patch | The subsequent final human review citation has no named durable section. Place M/Q/all S permalinks and the actual terminal review in the owning 16.3 spec on the record ref, then resolve its enclosing commit permalink after commit without self-reference. |
| LP-BH-8 | false; rejected | The governing receipt form is the dated owning spec plus CI, not a required original-message-coordinate schema. The requesting user explicitly re-establishes all roles, amendment approval and owner attestation in this turn; earlier C decisions remain nonoperative. No missing current authority or operative receipt is concealed by retaining historical quotations unchanged. |
| LP-BH-9 | low; rejected as spec-only | The C tuple and proposed-amendment language are preserved dated history; the later authorized-preparation and result sections explicitly identify M and the approved state. A new top-of-spec navigation edit would change this build's preserved spec prefix, which this review excludes. The standalone procedure begins with current conditional M state. |
| LP-BH-10 | false; rejected | The later completion section already explicitly says it reconciles the latest preparation checklist while preserving original bytes, and marks all three preparation results complete without claiming operative approval. A further cross-reference is a spec-only presentation change, not missing preparation work. |
| LP-BH-11 | low; patch for non-spec additions | Dense spacing occurs in the new procedure/context/ledger summaries and can obscure timestamps. Correct those newly added sentences only. Preserve historical/baseline text and this build's existing spec wording; no source or gate change is needed. |
| LP-P-1 | medium; patch | The two-hour rule starts at the last required same-attempt success, independently of later overall Quality completion. Clarify that all required successful step timestamps can establish a time-only deadline while overall Quality remains pending; partial results establish none, and capture/readiness still require overall success. |

Patch grouping after individual verdicts: LP-BH-1/11 correct new timestamp provenance and prose; LP-BH-2/3 clarify durable retention and hold termination; LP-BH-4/6/7 specify existing-record destinations and terminal tracking; LP-BH-5 names the already-open independent G-8 limitation; LP-P-1 clarifies existing cadence. These are direct documentation corrections within the authorized intent, with no new rule, schema, workflow, approval or execution authorization. No unrelated technical work is deferred. The three rejected findings leave all established decisions and historical records intact.


### Final parent observation — 2026-11-15

The parent's read-only batch started with UTC clock `2026-11-15T23:17:14Z` and completed before the next clock read `2026-11-15T23:18:19Z`. GitHub main remained M `b34be9245443d21b72a6076cf205bbbc8a8c521f`. Primary Quality 43771512600 attempt 1 remained in progress, with build-and-test still pending overall completion. Its [attempt-specific jobs](https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/actions/runs/43771512600/attempts/1/jobs?per_page=100) contained all eight jobs and all 32 required catalog/four Gate 2c/27 Epic 9 steps successful. Last required completion was **`2026-11-15T23:11:05Z`**, so M's independent time-only capture deadline is **`2026-11-16T01:11:05Z`**. Overall Quality success remains required; waiting for it does not pause this clock. These are metadata observations, not a new 16.1 capture or evidence admission.

R's no-capture deadline `2026-11-15T22:57:29Z` is expired. The original outer deadline remains **`2026-11-16T17:27:10Z`**. No deadline is renewed, and M's independently calculated cadence neither transfers R/C evidence nor authorizes an attempt. The procedure remains conditional on actual M-specific schedule/admission, complete writer/automation coverage and dated acknowledgments, separate Git/capture authority, passing overall Quality and valid exact-M receipts. The independent G-8 production halt remains. **Story 16.3 in-progress; G-3 open; Story 16.2 not invoked.** No new decision or Git authorization is requested by recording this observation.


### Preparation review completion and parent verification — 2026-11-15

The implementation agent applied the retained direct documentation corrections from LP-BH-1/2/3/4/5/6/7/11 and LP-P-1. The parent read the revised procedure and checked the actual controls: commit/run/observation timestamps are distinct; bootstrap and final receipts use the owning 16.3 spec on the separately authorized record ref; terminal tracking stays on that ref; durable record reachability continues after consumption; qualification ends without extending its hold; G-8 remains independently open; all-required-step success starts the two-hour clock even while overall Quality is pending. A final live-main/UTC recheck after durable final review prevents recognition for a drifted candidate. LP-BH-8/9/10 are rejected for their individually recorded reasons. No unrelated technical review work is deferred and no current owner decision is fabricated.

Passed after these corrections and the final metadata observation:

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` — “Story artifact validation passed.”
- `git diff --check` — no whitespace errors.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -` parent read-only assertions — five changed/untracked paths, all under `_bmad-output/`; four complete baseline-M prefixes preserved; full Story 16.1 SHA-256 `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`; unchanged sprint YAML semantics and open/in-progress states; HEAD/main M; empty staged diff and unchanged selected gitlink entries; CRLF/final newlines/no added trailing whitespace; eight new relative links/anchors valid; exact deadlines and durable record destinations present.

The nine earlier focused release-contract tests remain the passed control evidence; no runtime/release-control source changed, so those tests were not repeated for prose corrections. Review used a read-only unified diff from the preserved baseline plus the new file, with a separate current-preparation diff to distinguish already adopted history; no staging occurred. The user-authorized preparation is complete and reviewable. This completion does not change Story 16.3's in-progress status, G-3's open state, the original deadlines or any tuple/approval scope, and authorizes no branch, commit, push, capture, workflow or release.


## Authorized terminal disposition handoff — 2026-11-16

This section was amended in review loop 1. The [change log](#spec-change-log--terminal-disposition-loop-1) records the amendments and the KEEP instructions.

**Receipt.** At the parent's first UTC clock read after the answer arrived, `2026-11-16T10:10:24Z` (receipt observation, not an authoring time), the requesting user jpiquot, acting as Release Owner with Architect involvement under provision 5 of the [approved amendment](../../../sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#planning-approval-receipt--2026-11-15), answered two parent questions. The parent wrote every option label and description.

1. **Disposition — “End; correct course”.** End the M attempt and record the terminal blocker. The accountable next action is a `bmad-correct-course` on G-3 candidate identity. The selected description summarized the blocker as “three candidates (C, R, M) were each lost to main drift within hours, so exact-FrontComposer-main identity can't be met in this auto-committing workspace.” Preserve that quote as the answered text. Then record the factual correction from the observations below: the summary is wrong for M and imprecise for C and R. The correction leaves the selected disposition and next action unchanged, because the correct course's scope covers both actual causes. The description offered one example direction, “approve the runtime tuple (EventStore/Builds/catalog) and have release verify it”. It is input to that correct course only, never an adopted rule. The question stated that every option keeps G-3 open, keeps 16.3 in-progress and leaves all C/R/M history unchanged. No due date, calendar, escalation trigger or schedule was supplied.
2. **Git target — “Current branch, no commit”.** Edit in place; no staging, commit or push; the user decides Git afterwards. The question stated that the procedure's keep-off-main rule existed only to protect M's candidacy, which drift had already ended. When the question was posed, after the parent's `2026-11-16T08:43:16Z` reads, the checkout was `docs/story-16-2-not-invoked` with unpushed `c215a54ecfde7e18d3e80b81da2994a0e64979b1`. Before the answer arrived, workspace `/pushall` merged that branch into main as `ebd3f76dc0b320d455917c593ff86526b58d0c77` (commit time `2026-11-16T08:48:14Z`) and left this checkout on a clean `main`. Applying the answer to this `main` working tree is the **parent's interpretation**: it involves no checkout switch and no Git action by this build. The parent presents that interpretation to the user for confirmation at completion. Workspace `/pushall` may commit these edits straight to main, and that would be the user's Git action.

### Parent observations supplied to this disposition

The parent's read-only checks completed by `2026-11-16T10:29:40Z`. The implementation agent makes no remote call and never substitutes these observations for a capture. Times are commit times unless stated otherwise.

- **C and R were superseded by their own record lineage.** C `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc` (19:53:48Z) was followed on first-parent main by `902fe13fc411c9eb7cd3786180761a904a3b47fb` (20:39:25Z, governance/cadence docs). Next came R `695d23149c56a6104e81d23a54116b4fb914df95` (20:41:28Z), the commit that records C's own 16.1 capture. R was followed by M `b34be9245443d21b72a6076cf205bbbc8a8c521f` (22:50:16Z, “fix: story 16.3”), which records R-time amendment adoption and review. This is the self-record cycle named in the amendment's [review clarification 2](../../../sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#review-clarifications--2026-11-15).
- **M expired while still main.** M stayed main until `11c8377a858a756c4e4069bf08e62db1f58e1733` (2026-11-16T05:01:35Z), unrelated mutation work; that is about six hours. M's capture deadline `2026-11-16T01:11:05Z` expired while M was still main. M was not lost to drift. Its capture never ran because the procedure's preconditions were never supplied: an M-specific admission and schedule, a complete writer roster with dated acknowledgments, and Git authorization for the record ref. The non-adopted `2026-11-16T02:50:16Z` handling target also passed. M Quality 43771512600 attempt 1 completed `success` (last updated `2026-11-15T23:19:08Z`) and CI 43771512961 attempt 1 succeeded. No M Tuple Record or M decision exists.
- **Drift after M, first-parent order.**
  - `11c8377a…` (unrelated; push Quality 43807619578 and CI 43807620376 succeeded).
  - `51d13970384597fc92dd3c5790c20e1dc11dcee7` (16.3 lineage-preparation records).
  - `fb454047dbf45f2bbd1a58bd6b84bb7ef056a3e2` (16.2 records).
  - `33e71036c04f2b99955376e9c90cbb1fc3a81e64` (08:07:01Z, `/pushall` gitlink sync).
  - Merge `ebd3f76dc0b320d455917c593ff86526b58d0c77` (08:48:14Z). Its second parent `c6233bdaf445d6a87e465a1e67f9eb266b0e322f` is a `/pushall` gitlink sync on `docs/story-16-2-not-invoked`, whose parent is the 16.2 closure `c215a54e…`. It brought the second gitlink move to main, so on first-parent history that move appears at `ebd3f76d…`.
- **Tuple drift.**
  - EventStore moved `fdb59895975e86a1e234325a01237f259cdbd53b` → `eecc0e4da70a0d64aaeff4fb75cdc06f94eb7563` (`33e71036…`) → `97c02f7bf99a694528a2b15f0b3b0a6e5fb10e9d` (`c6233bda…`, reaching main at `ebd3f76d…`).
  - Builds moved `73e60af8a1fcdf3f06726d5d1b6e1199cce778ee` → `801f268cd1b37ecae41d4fb20d115c055b4c5793` → `65fd22f37b9fad64b595841923cdbe050563ab99` in the same commits.
  - Catalog `Props/Directory.Packages.props`:
    - At `73e60af8…`: empty-property default `5.1.0`; the SDK42-view selector yields `4.2.0`.
    - At `801f268c…`, the first move: the default is already `5.1.1`, and the SDK42 selector line gains `('$(UseHexalithProjectReferences)' != 'true' or '$(HexalithEventStoreFromSource)' == 'false')` gating. The selection logic changed, not only the value.
    - At `65fd22f3…`: default `5.1.1`, with the same gating.
  - The root `Directory.Packages.props` at HEAD sets no `HexalithEventStoreVersion`.
  - All four coordinates differ from C, R and M. This is an observation, not a Tuple Record.
- **Red current main.** All four push runs failed at attempt 1: `33e71036…` CI 43828712114 and Quality 43828712236, and `ebd3f76d…` CI 43834275373 and Quality 43834274896. They fail at the same steps:
  - CI job dependency-governance, at “Collect exact graph diff and affected-module proof” and “Enforce dependency-governance result”.
  - Quality job build-and-test, at “Prepare exact governance catalog objects”, then “Quarantine Summary” and “Coverage Summary”.

  The pattern matches a gitlink-bump seal transition; this disposition does not diagnose it. No current candidate is green.
- **Release 43810326251** (`workflow_dispatch` on `11c8377a…`, actor jpiquot, created `2026-11-16T05:27:14Z`) was waiting on `production` at `08:43Z`.
  - Its `prepare-candidate` job was cancelled at `09:47:35Z`, `release` was skipped and `verify-publication` was cancelled. The run was last updated `09:48:18Z`, before the receipt.
  - No release job ran, and the read does not expose who cancelled it.
  - It targeted a non-candidate commit while G-3 was open and the independent G-8 production halt remained. It is an observation only, not a G-3 action.
- ListAgents near `08:44Z` showed peer sessions conversations, platform, memories and mcpcli, none named for FrontComposer. That is not writer-coverage evidence.

## Tasks & Acceptance — terminal disposition

- [x] `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` — append `## M terminal disposition — 2026-11-16` with:
  - signer/capacity, the receipt observation and the selected options quoted;
  - the correction of the parent-authored summary;
  - the ended M attempt and the end of any remaining hold reliance;
  - the per-candidate concrete blocker: C/R self-record supersession, M expiring while still main because preconditions were never supplied, later main/gitlink/catalog drift including the selection-logic change, and red current main with its failing steps;
  - the accountable next action, closure condition and “No due date supplied”;
  - the downstream effect and the post-rejection rule;
  - G-8 and the release observation;
  - the durability status and the Git interpretation.

  Then reconcile these checkboxes and record the actual verification. Leave the frontmatter workflow fields (`status`, `baseline_commit`, `review_loop_iteration`) as the parent sets them.
- [x] `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/legacy-evidence/epic-16-lineage-procedure-2026-11-15.md` — append `## Terminal disposition — 2026-11-16`: the M procedure is ended, was never executed and must not be executed; link the owning section. Its off-main storage reasoning remains history and correct-course input only. Do not claim that the stop rules' terminal-record destination “applied only to an executed attempt”. State the actual basis instead: the user's answer, given after the question stated that the off-main rule only protected M's candidacy. Then state the durability status below.
- [x] `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md` — append the latest state: M ended, the corrected blocker, current tuple drift, the next action with its downstream effect, durability and G-3 open. Link provision 5 to the approved amendment.
- [x] `_bmad-output/initiative-frontcomposer/deferred-work.md` — append one dated section in the ledger's existing Epic 16 style (heading plus one `source_spec`/`summary`/`evidence` entry). Name the G-3 candidate-identity correct course, owner jpiquot (Release Owner with Architect involvement), the closure condition and this spec as source. Use the corrected blocker evidence.
- [x] `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` — make these three changes and no semantic change; 16.1 and 16.2 stay `done`, 16.3 and `epic-16` stay `in-progress`:
  - add one dated comment between the 16.2 and 16.3 rows;
  - append one dated pointer comment line directly after the trailing Epic 16 block's last line, `# 16.1 done;16.2 not invoked/backlog;16.3 in-progress; Epic16/G-3 open.`, saying the procedure ended and the disposition was received at `2026-11-16T10:10:24Z`;
  - update both `last_updated` values in their existing formats.

**Next action, closure and downstream effect.**
- **Next action:** jpiquot runs `bmad-correct-course` on G-3 candidate identity: what a migration approval binds to, how release verifies it, and whether the coordination, cadence and record-lineage controls remain. It must address both actual causes above: self-record supersession for C and R, and preconditions unmet within the two-hour window for M.
- **Closure:** that proposal is approved or rejected.
- **No due date or escalation trigger was supplied, and none is invented.** The earlier four-working-hour rule concerned the now-ended M drift handling and creates no new due date.
- **If the proposal is rejected,** the existing approved rules continue unchanged: any fresh attempt needs a separately explicit named schedule of at most 24 hours and its own evidence and decisions (provision 5).
- **Until closure,** no fresh attempt is scheduled and no recapture runs.
- **Downstream:** [Epic 16 context](../../../archive-v6/epic-16-context.md) states that Epic 17's final Product readiness decision waits on G-3 evidence, so it keeps waiting through this open next action.

**Deadline and durability.** jpiquot's disposition was received at `2026-11-16T10:10:24Z`, before the outer deadline `2026-11-16T17:27:10Z`. It is written into this working tree and preserved in the owner decision conversation. Under the user's “no commit” answer, repository durability is the user's Git action. Until a commit containing these records is reachable on `origin`, report missing repository durability as an open item. If no such commit is reachable by `2026-11-16T17:27:10Z`, that missing durability is the remaining blocker to report. Never claim that the records were committed or that durability is met. Nothing is extended.

Given the answer, when recorded, then both selected options are quoted and the inaccuracy of the parent-authored summary for M is corrected without altering the quote or the decision. jpiquot is named as Release Owner with Architect involvement. The receipt observation time is used, with no invented authoring time, due date, trigger, roster or acknowledgment.

Given C, R and M, when the blocker is stated, then each candidate's cause matches the first-parent history above, and later drift is described in first-parent terms.

Given M's expiry and drift, when the attempt ends, then no capture, migration decision, recapture, dispatch or new attempt is created. C's three decisions stay nonoperative, G-3 stays open and 16.3 stays in-progress.

Given uncommitted records, when the deadline duty is described, then the records claim only timely receipt and working-tree recording, and they state the repository-durability condition.

Given the correct-course next action, when tracked, then its example direction is input only, the Epic 17 dependency and the post-rejection rule are stated, and no planning artifact or rule changes.

Given the diff, then exactly these five files under `_bmad-output/implementation-artifacts/` change. Every HEAD byte is unchanged, with only these exceptions:
- the spec frontmatter workflow fields;
- the two sprint `last_updated` values plus the two added sprint comment lines;
- this section's checkboxes.

Story 16.1's SHA-256 stays `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`, and HEAD, index and gitlinks are unchanged.

**Boundaries.**
- No staging, commit, push, branch, switch, stash, reset or clean.
- No workflow dispatch, no remote call, and no submodule or gitlink change.
- No edit to Story 16.1, Story 16.2, planning artifacts or the frozen block.
- Workspace `/pushall` may commit working-tree edits at any time; that is the user's Git, never this build's.

**Verification.** The frontmatter-baseline validator form fails on unrelated later main commits (stale baseline: the `11c8377a…` mutation work, gitlinks and 16.2). Validate this round against current HEAD with:

```bash
run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md --base ebd3f76dc0b320d455917c593ff86526b58d0c77
```

Also run:
- `git diff --check`;
- the Story 16.1 SHA-256 check;
- disposable `run-with-temp` read-only assertions for scope, HEAD-byte preservation (compare checked-out bytes via `git cat-file --filters`), sprint YAML semantics, CRLF and final newlines, new link/anchor resolution (report raw and unique counts), and unchanged HEAD, index and gitlinks.

Record the actual results. There is no runtime change, so add no tests.

## Review Triage Log

### Terminal disposition — 2026-11-16 (review loop 1)

All three layers returned before triage:
- Blind Hunter: floor 6, 12 findings. Its multi-claim findings BH-11 and BH-12 are split below so that each claim gets one verdict.
- Edge Case Hunter: 11 findings.
- Verification Gap: no gaps, and one other finding.

The reviewed content was this round's delta from HEAD `ebd3f76dc0b320d455917c593ff86526b58d0c77` to the working tree. Earlier 16.3 rounds were reviewed and committed at `51d13970…`, and the frontmatter `baseline_commit` predates unrelated main work.

| Finding | Verdict and route | Verified evidence |
|---|---|---|
| TD-BH-1 | low; rejected (carried BH-1) | carried — `status: 'in-review'` is step 4's transient review state. The parent restores `in-progress` after review, and the sprint row stays `in-progress`. The verification account's “unchanged” claim was true when the check ran. |
| TD-BH-2 | medium; bad_spec (G1) | First-parent log: M `b34be924…` (22:50:16Z) stayed main until `11c8377a…` (05:01:35Z), so its 01:11:05Z capture deadline expired while M was still main. The cause is preconditions that were never supplied, not drift. The handoff's quoted, parent-authored option summary seeded the misstatement. |
| TD-BH-3 | medium; bad_spec (G1) | C was followed by `902fe13f…`, then by its own capture record `695d2314…` (R); R was followed by its own records commit `b34be924…` (M). This is the amendment's clarification-2 self-record cycle, which the blocker omitted. |
| TD-BH-4 | low; bad_spec (G7) | Builds `801f268c…` already defaults to 5.1.1 and adds `UseHexalithProjectReferences`/`HexalithEventStoreFromSource` gating to the SDK42 selector; `73e60af8…` has neither. The records checked only the end points. |
| TD-BH-5 | medium; bad_spec (G2) | The procedure's stop rules ask for committed terminal records within the deadline, or a reported missing-durability blocker. The handoff's “satisfies provision 5's duty” and the records' “applied only to an executed attempt” both overstate. The basis that holds is the user's no-commit answer, given after the question stated the off-main rule's narrow purpose. |
| TD-BH-6 | low; rejected | The procedure banner already reads “execution blocked”, so nothing invites a reader to execute it. The ended state is appended under the append-only rule, and rewriting the banner needs an exception for little benefit. |
| TD-BH-7 | low; bad_spec (G3) | Merge `ebd3f76d…` (08:48:14Z) landed after the question was posed (after the 08:43:16Z reads) and before the 10:10:24Z answer. The handoff asserted compliance instead of recording the parent's interpretation for confirmation. No Git action occurred. |
| TD-BH-8 | medium; bad_spec (G4) | `../../../archive-v6/epic-16-context.md` states that Epic 17's final readiness waits on G-3. The records omitted that, and the existing provision-5 rule that applies after a rejection. No due date or trigger may be invented, because the user supplied none. |
| TD-BH-9 | low; bad_spec (G5) | The G-8 restatement was dropped. The run's jobs show `prepare-candidate` cancelled at 09:47:35Z and `release` skipped, before the 10:10:24Z receipt, so the “9 seconds after receipt” inference is false. The canceller is not exposed. |
| TD-BH-10 | low; bad_spec (G6) | Current main's CI and Quality fail at the same named steps as `33e71036…`, but the records named the steps only for `33e71036…`. |
| TD-BH-11a | low; bad_spec (G8) | The handoff's task heading was not a validator-recognized form, so the five checkboxes only produced non-failing notices. The amended handoff uses `Tasks & Acceptance — terminal disposition`. |
| TD-BH-11b | false; rejected | The five planning paths are explicitly labelled “pre-existing … unchanged by this disposition”. The validator requires each File List path to match a change, so the labels make the scope explicit rather than blurring it. |
| TD-BH-12a | low; rejected | The workflow's own defer format is the legacy `source_spec` bullet, and every earlier Epic 16 ledger section is prose. The item is a human-owned governance decision tracked in the sprint and context. Converting it to a sweep-triaged DW entry would expose it to automated resolution, which is more than a direct correction. |
| TD-BH-12b | false; rejected | The ledger section explicitly states that it supersedes the preceding pending state “from that receipt onward” and that those sections remain history. |
| TD-BH-12c | low; patch (carried into re-derivation) | The context cited provision 5 without the amendment link; the amended task now requires the link. |
| TD-BH-12d | low; patch (carried into re-derivation) | The verification said “nine” new links, but the raw count is 10 and the unique count 9. The amended verification asks for both counts. |
| TD-ECH-1 | low; rejected (carried BH-1) | carried — same transient-status claim as TD-BH-1. |
| TD-ECH-2 | medium; bad_spec (G2) | Same root cause as TD-BH-5: the deadline claim rested on uncommitted edits. |
| TD-ECH-3 | medium; bad_spec (G4) | The missing due date or trigger is the owner's actual answer. Record the Epic 17 effect and the existing post-rejection rule; inventing a review trigger is not allowed. |
| TD-ECH-4 | low; rejected | Same claim and reasoning as TD-BH-12a. |
| TD-ECH-5 | low; bad_spec (G3) | Same root cause as TD-BH-7. The edits stay working-tree only, and the parent presents the interpretation at completion. |
| TD-ECH-6 | low; bad_spec (G9) | `../../../archive-v6/sprint-status.yaml` lines 1324–1328 still describe the conditional procedure with the disposition “due … unchanged”. The handoff's “one dated comment” did not name that trailing block. |
| TD-ECH-7 | low; bad_spec (G8) | Same as TD-BH-11a. |
| TD-ECH-8 | low; rejected (carried BH-1) | carried — the checked task's “keep in-progress” intent holds once the parent restores the status after review. |
| TD-ECH-9 | low; rejected (carried BH-1) | carried — the append-only claim excludes the parent's frontmatter workflow fields, which the amended AC now names. |
| TD-ECH-10 | medium; bad_spec (G2) | Same root cause as TD-BH-5: the stop rule's fallback wording is not limited to executed attempts. |
| TD-ECH-11 | low; bad_spec (G1) | `c215a54e…` and `c6233bda…` are second-parent commits of merge `ebd3f76d…`. A first-parent bisect places the second gitlink move at `ebd3f76d…`. |
| TD-VG-O1 | low; rejected (carried BH-1) | carried. Step 5's done/review sync would contradict the frozen intent that 16.3 stays in-progress until operative approvals exist. The parent keeps 16.3 in-progress and leaves any closure to the user. |

Grouping after the individual verdicts:
- **G1:** blocker causal account (TD-BH-2, TD-BH-3, TD-ECH-11).
- **G2:** deadline/durability overclaim (TD-BH-5, TD-ECH-2, TD-ECH-10).
- **G3:** Git-target interpretation (TD-BH-7, TD-ECH-5).
- **G4:** downstream and post-closure effect (TD-BH-8, TD-ECH-3).
- **G5:** G-8 and release facts (TD-BH-9).
- **G6:** red-run steps (TD-BH-10).
- **G7:** catalog selection change (TD-BH-4).
- **G8:** task heading (TD-BH-11a, TD-ECH-7).
- **G9:** stale sprint trailing block (TD-ECH-6).

G1, G2 and G3 originate in this handoff's own wording, so the entries route to bad_spec and loop back. The two patch items are carried into the amended tasks. Rejected findings leave every record unchanged.

## Spec Change Log — terminal disposition loop 1

- **Trigger:** review loop 1 findings G1–G9 above, with medium findings TD-BH-2/3/5/8 and TD-ECH-2/3/10.
- **Amended:** this handoff (outside the frozen block). The amendments:
  - mark the option text as parent-authored and require correcting it for M;
  - add first-parent supersession facts for C/R/M, the catalog selection change at `801f268c…`, the failing steps for current main, and the release-job facts with G-8;
  - restate the Git target as the parent's interpretation;
  - replace “satisfies provision 5's duty” with a timely-receipt plus repository-durability condition;
  - add the Epic 17 dependency and the post-rejection rule;
  - name the sprint trailing-block pointer;
  - use a validator-recognized task heading;
  - name the frontmatter workflow-field exception.
- **Known-bad state avoided:** records claiming that M was lost to drift; records claiming the deadline duty was satisfied by uncommitted edits; records asserting that a branch-target substitution complied with the answer; the stop-rule fallback dismissed as executed-attempt-only; a stale “due … unchanged” sprint note.
- **Reverted:** this build's first-derivation edits to all five files, restored to HEAD `ebd3f76dc0b320d455917c593ff86526b58d0c77`. Disposable copies remain outside the repository.
- **KEEP:**
  - section headings and anchors: spec `## M terminal disposition — 2026-11-16`, procedure `## Terminal disposition — 2026-11-16`, context `## M terminal disposition — 2026-11-16`, ledger `## Epic 16 M terminal disposition — 2026-11-16`;
  - the signer/capacity paragraph citing the five-capacity confirmation (`2026-11-15T21:49:02Z`, [human response](#human-response-and-incident-disposition--2026-11-15)) and the planning receipt (`2026-11-15T21:58:49Z`), with no capacity inferred;
  - receipt-observation wording (not an authoring time; decision date 2026-11-16 UTC);
  - full SHAs, run IDs and the per-commit gitlink transitions;
  - the example direction as input only, and “No due date supplied”;
  - C's three decisions nonoperative, linked to [migration decisions](#migration-decisions-received--2026-11-15);
  - the closing status line “Story 16.1 done; Story 16.2 done as not invoked; Story 16.3 in-progress; Epic 16 / G-3 open. Migration approval: not claimed.”;
  - the sprint comment between the 16.2 and 16.3 rows, with header `# last_updated: YYYY-MM-DD` and body `last_updated: MM-DD-YYYY HH:MM`;
  - a File List with the five changed paths plus the five 2026-11-15 planning paths labelled pre-existing, because the validator needs that against `--base`;
  - verification comparing checked-out bytes via `git cat-file --filters`, with the validator run against `--base ebd3f76dc0b320d455917c593ff86526b58d0c77`.

## M terminal disposition — 2026-11-16

**Signer and capacity.** Jérôme Piquot (`jpiquot`/Administrator), acting as Release Owner with Architect involvement under provision 5 of the [approved amendment](../../../sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#planning-approval-receipt--2026-11-15). The authority source is the separate five-capacity confirmation recorded at `2026-11-15T21:49:02Z` ([human response](#human-response-and-incident-disposition--2026-11-15)) and the planning receipt received `2026-11-15T21:58:49Z`. No capacity is inferred from another.

**Receipt observation.** `2026-11-16T10:10:24Z` is the parent's first UTC clock read after the answer arrived. It is a receipt observation, not an authoring time; no authoring time was supplied. Decision date: 2026-11-16 (UTC). The parent wrote every option label and description.

**Selected options, as answered.**

1. **“End; correct course”**: end the M attempt and record the terminal blocker. The accountable next action is a `bmad-correct-course` on G-3 candidate identity. The selected description's summary is preserved as answered: “three candidates (C, R, M) were each lost to main drift within hours, so exact-FrontComposer-main identity can't be met in this auto-committing workspace.” Its example direction, “approve the runtime tuple (EventStore/Builds/catalog) and have release verify it”, is input to that correct course only, never an adopted rule.
2. **“Current branch, no commit”**: edit in place; no staging, commit or push; the user decides Git afterwards.

The question stated that every option keeps G-3 open, keeps 16.3 in-progress and leaves all C/R/M history unchanged. No due date, calendar, escalation trigger or schedule was supplied.

**Correction of the parent-authored summary.** The quoted summary is wrong for M and imprecise for C and R. C and R were not lost to unrelated drift: each was superseded on first-parent main by its own record lineage, the self-record cycle named in the amendment's [review clarification 2](../../../sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#review-clarifications--2026-11-15). M was not lost to drift at all: it stayed main for at least six hours, its capture never ran because the procedure's preconditions were never supplied, and its capture deadline expired while it was still main. The quote and the selected options stay as answered. The correction changes neither the disposition nor the next action, because the correct course's scope covers both actual causes.

**The M attempt is ended.** The conditional [M lineage procedure](../legacy-evidence/epic-16-lineage-procedure-2026-11-15.md#terminal-disposition--2026-11-16) ends without ever having been executed. No M admission, schedule, complete writer roster, dated acknowledgment, record ref, M Tuple Record or M migration decision was created, and none is created now. Any remaining reliance on the owner-attested qualification hold that began `2026-11-15T21:58:49Z` ends with this named terminal blocker disposition; the observed R-to-M change had already ended its continuity for M. Nothing is continued, renewed, backdated or transferred. No capture, recapture, workflow dispatch or new attempt follows.

**Concrete blocker, per candidate.** Candidates are listed in first-parent order. Times are commit times, on 2026-11-15 unless dated otherwise.

- **C `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc` (19:53:48Z): superseded by its own record lineage.** First-parent main moved to `902fe13fc411c9eb7cd3786180761a904a3b47fb` (20:39:25Z, governance/cadence docs) and then to R, the commit that records C's own 16.1 capture. C's timely accepted capture (primary Quality 43755163930 attempt 1) remains history. Its capture deadline `2026-11-15T22:12:06Z` has passed, and its three [migration decisions](#migration-decisions-received--2026-11-15) stay nonoperative.
- **R `695d23149c56a6104e81d23a54116b4fb914df95` (20:41:28Z): superseded by its own records commit.** R was followed by M (“fix: story 16.3”), which records R-time amendment adoption and review. R's Quality 43759663406 attempt 1 succeeded, but R has no capture and no decisions, and its capture deadline `2026-11-15T22:57:29Z` expired.
- **M `b34be9245443d21b72a6076cf205bbbc8a8c521f` (22:50:16Z): expired while still main.** M stayed main at least until `11c8377a858a756c4e4069bf08e62db1f58e1733`, whose commit time is 2026-11-16T05:01:35Z and whose push Quality 43807619578 was created at `2026-11-16T05:01:57Z` (parent observation); that is at least six hours. Its capture deadline `2026-11-16T01:11:05Z` expired while M was still main. The capture never ran because the procedure's preconditions were never supplied. They were required before step 1 and were still unsupplied at the receipt: an M-specific admission and schedule, a complete writer roster with dated acknowledgments, and Git authorization for the record ref. The non-adopted `2026-11-16T02:50:16Z` handling target also passed. M Quality 43771512600 attempt 1 completed `success` (last updated `2026-11-15T23:19:08Z`) and CI 43771512961 attempt 1 succeeded. No M Tuple Record or M decision exists.
- **Later main, gitlink and catalog drift, in first-parent order.**
  - `11c8377a…`: unrelated mutation work; push Quality 43807619578 and CI 43807620376 succeeded.
  - `51d13970384597fc92dd3c5790c20e1dc11dcee7`: 16.3 lineage-preparation records.
  - `fb454047dbf45f2bbd1a58bd6b84bb7ef056a3e2`: 16.2 records.
  - `33e71036c04f2b99955376e9c90cbb1fc3a81e64` (2026-11-16T08:07:01Z, `/pushall` gitlink sync): EventStore `fdb59895975e86a1e234325a01237f259cdbd53b` → `eecc0e4da70a0d64aaeff4fb75cdc06f94eb7563`; Builds `73e60af8a1fcdf3f06726d5d1b6e1199cce778ee` → `801f268cd1b37ecae41d4fb20d115c055b4c5793`.
  - Merge `ebd3f76dc0b320d455917c593ff86526b58d0c77` (2026-11-16T08:48:14Z): its second parent `c6233bdaf445d6a87e465a1e67f9eb266b0e322f` is a `/pushall` gitlink sync on `docs/story-16-2-not-invoked`, whose parent is the 16.2 closure `c215a54ecfde7e18d3e80b81da2994a0e64979b1`. It brought EventStore → `97c02f7bf99a694528a2b15f0b3b0a6e5fb10e9d` and Builds → `65fd22f37b9fad64b595841923cdbe050563ab99` to main, so on first-parent history that second move appears at `ebd3f76d…`.

  The Builds catalog `Props/Directory.Packages.props` changed its selection logic, not only a value. At `73e60af8…` the empty-property default is `5.1.0` and the SDK42-view selector yields `4.2.0`. At the first move, `801f268c…`, the default is already `5.1.1`, and the SDK42 selector gains `('$(UseHexalithProjectReferences)' != 'true' or '$(HexalithEventStoreFromSource)' == 'false')` gating. `65fd22f3…` keeps default `5.1.1` with the same gating. The root `Directory.Packages.props` at HEAD sets no `HexalithEventStoreVersion`. All four coordinates of current main differ from C, R and M. This is an observation, not a Tuple Record.

  The parent's later read-only review supplied the following observations. They are correct-course input only and change no rule or decision.

  **Full first catalog change.** The `73e60af8…`→`801f268c…` change to that file has 9 insertions and 6 deletions:
  - the EventStore default `5.1.0`→`5.1.1`, with source-mode gating on the SDK42 selector;
  - the same gating on the SDK42 OpenAPI pair (`HexalithAspNetCoreOpenApiVersion` `10.0.15`, `HexalithOpenApiVersion` `2.13.0`);
  - `HexalithFoldersVersion` `1.4.0`→`2.0.0`;
  - a new SDK42 `HexalithMcpCliVersion` `2.0.1` pin.

  FrontComposer's `deps.local.props` sets `HexalithEventStoreFromSource` to true and `deps.nuget.props` sets it to false, so from `801f268c…` onward SDK42-view projects resolve `4.2.0` only outside source mode.

  **Runtime unchanged from C through `fb454047…`.** From C through `fb454047dbf45f2bbd1a58bd6b84bb7ef056a3e2`, EventStore `fdb59895…`, Builds `73e60af8…`, catalog default `5.1.0` and the absent root preset stayed the same. Only the FrontComposer commit changed, over commit times from 19:53:48Z up to the 2026-11-16T08:07:01Z move in `33e71036…`. C's decisions stay nonoperative, and nothing transfers.

  **Both tuple moves were workspace `/pushall` gitlink syncs.** `33e71036…` and `c6233bda…` are both `/pushall` gitlink syncs. `c6233bda…` was committed at 2026-11-16T08:47:45Z, while the owner question was open, and was not visible to the 08:44Z ListAgents read. This is a further input to the correct course's coordination controls, alongside the two causes.

  **Other gitlinks also moved.**
  - At `33e71036…`: AI.Tools `17a37d83`→`7ef8166e`, Commons `fbf4e942`→`ab5e92fa`, Memories `b7e19503`→`fad5ec5e`, Parties `e59aed9c`→`d4a71068`, Platform `f6f85032`→`17b1f688`, PolymorphicSerializations `e97b5693`→`476cfcca`, Tenants `2ec93839`→`8aa6f169`.
  - At `c6233bda…`: Memories `fad5ec5e`→`9d87500e`, Platform `17b1f688`→`ead9ff0d`.
- **Red current main.** All four push runs failed at attempt 1: `33e71036…` CI 43828712114 and Quality 43828712236, and `ebd3f76d…` CI 43834275373 and Quality 43834274896. Both commits fail at the same steps: CI job dependency-governance at “Collect exact graph diff and affected-module proof” and “Enforce dependency-governance result”; Quality job build-and-test at “Prepare exact governance catalog objects”, then “Quarantine Summary” and “Coverage Summary”. The pattern matches a gitlink-bump seal transition; this disposition does not diagnose it. No current candidate is green.

The run results and release-job facts are the parent's read-only observations, completed by `2026-11-16T10:29:40Z`. This build made no remote call and substitutes none of them for a capture. Read-only local Git confirms the first-parent chain and its commit times, the merge parents, the EventStore/Builds gitlinks at each commit, both catalog changes at `801f268c…`, the `5.1.1` default and gating at `65fd22f3…`, and the absence of a root `HexalithEventStoreVersion` at HEAD. These local reads evaluate no runtime compatibility.

**Accountable next action.** jpiquot runs `bmad-correct-course` on G-3 candidate identity: what a migration approval binds to, how release verifies it, and whether the coordination, cadence and record-lineage controls remain. It must address both actual causes: self-record supersession for C and R, and M's preconditions, which were required before step 1 and still unsupplied at the receipt. The `/pushall` gitlink-sync observation above is a further input to its coordination controls. Per parent observation, two existing action items in `../../../archive-v6/sprint-status.yaml` are related, and neither changes here. E11R-AI-1 (open, gate G-3, owner Architect + Release Owner) is the item the correct course will likely redefine. E12R-AI-2 (in-progress), whose text includes “stop bundling pinned-submodule gitlink bumps into story or spec commits”, bears on the red current main. The example direction above is input only. No planning artifact, selector, gate, receipt requirement, action item or rule changes here.

**Closure condition.** That correct-course proposal is approved or rejected. If it is approved, its adopted provisions govern G-3 and 16.3. The owner did not address withdrawal or revision; either leaves the item open. **No due date supplied.** No due date, calendar or escalation trigger was supplied, and none is invented. No fresh attempt is scheduled and no recapture runs. That describes the current state, not a new bar: provision 5's separately explicit named schedule stays available to the owner.

**Four-working-hour rule.** The approved rule in [PRD §0.1](../../../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates), the [architecture Active-Identity invariant](../../../architecture-frontcomposer/architecture-frontcomposer.md#eventstore-active-identity-invariant) and the [Epic 16 qualification text](../../../archive-v6/epics.md#epic-16-maintainers-verify-and-approve-exact-runtime-compatibility) still applies. The Release Owner, with Architect involvement, records a bounded disposition within four working hours of drift, missing authority, failed qualification, timeout or a latest-main lineage conflict. The options are to schedule one fresh attempt, reject with corrective work, or request an explicit planning amendment. M's `2026-11-16T01:11:05Z` timeout and the later drift engaged that rule. No working calendar was supplied, so timeliness cannot be measured; the receipt came about nine elapsed hours after the timeout. This disposition is the rule's “request an explicit planning amendment” option, bounded by its approve-or-reject closure. No time bound was supplied for the amendment itself, and the non-adopted procedure's “bounded due” suggestion stays unmet.

**Downstream effect and post-rejection rule.** [Epic 16 context](../../../archive-v6/epic-16-context.md#cross-story-dependencies) states that Epic 17's final Product readiness decision waits on G-3 evidence, so it keeps waiting through this open next action. If the proposal is rejected, the existing approved rules continue unchanged: any fresh attempt needs a separately explicit named schedule of at most 24 hours and its own evidence and decisions (provision 5).

**G-8 and the release observation.** The independent G-8 production halt in [PRD §0.1](../../../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) remains open; this disposition neither resolves nor relies on it. Release 43810326251 (`workflow_dispatch` on `11c8377a…`, actor jpiquot, created `2026-11-16T05:27:14Z`) was waiting on `production` at `08:43Z`. Its `prepare-candidate` job was cancelled at `09:47:35Z`, `release` was skipped and `verify-publication` was cancelled. The run was last updated `09:48:18Z`, before the receipt. No release job ran, and the read does not expose who cancelled it. It targeted a non-candidate commit while G-3 was open and the G-8 halt remained. It is an observation only, not a G-3 action. ListAgents near `08:44Z` showed peer sessions conversations, platform, memories and mcpcli, none named for FrontComposer. That is not writer-coverage evidence, and no roster or acknowledgment is invented.

**Durability and deadline.** jpiquot's disposition was received by `2026-11-16T10:10:24Z` (first clock read after receipt), before the outer deadline `2026-11-16T17:27:10Z`. The disposition is made and preserved in the owner decision conversation for this disposition, Claude Code session `f1c496f3-d5c9-4e70-9e18-2c6ba8cc8d69`, which is distinct from the earlier thread `01a1e169-527e-7800-bc63-aa56bca0b1eb`. As of this build (`2026-11-16T11:03:16Z`), these records are in the working tree and this build committed nothing. They claim only that timely receipt and that recording. Under the user's “no commit” answer, repository durability is the user's Git action. The first commit carrying these records that is reachable on `origin` closes the durability item by itself: its commit and push metadata is the evidence, and no follow-up edit is needed. If no such commit is reachable by `2026-11-16T17:27:10Z`, jpiquot as Release Owner reports missing repository durability as the remaining blocker in that owner decision conversation. Repository durability is not claimed here, and nothing is extended.

**Git interpretation.** When the question was posed, the checkout was `docs/story-16-2-not-invoked` with unpushed `c215a54ecfde7e18d3e80b81da2994a0e64979b1`. Before the answer arrived, workspace `/pushall` merged that branch into main as `ebd3f76dc0b320d455917c593ff86526b58d0c77` (2026-11-16T08:48:14Z) and left this checkout on a clean `main`. Applying “Current branch, no commit” to this `main` working tree is the **parent's interpretation**, which the parent presents to the user for confirmation. The user's confirmation or contrary direction will be recorded in a later dated section of this spec. If it is contrary, the user directs relocation; anything workspace `/pushall` has already committed stays as history. As of this build (`2026-11-16T11:03:16Z`), this build switched no checkout and staged, committed or pushed nothing. Workspace `/pushall` may commit these edits straight to main; that would be the user's Git action. The answer reports no change in EventStore authority, so Story 16.2 stays closed as not invoked.

**Story 16.1 done; Story 16.2 done as not invoked; Story 16.3 in-progress; Epic 16 / G-3 open. Migration approval: not claimed.**

### File List

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/legacy-evidence/epic-16-lineage-procedure-2026-11-15.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`
- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md` — pre-existing: changed by the 2026-11-15 adoption round, unchanged by this disposition
- `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md` — pre-existing: changed by the 2026-11-15 adoption round, unchanged by this disposition
- `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` — pre-existing: changed by the 2026-11-15 adoption round, unchanged by this disposition
- `_bmad-output/initiative-frontcomposer/archive-v6/epics.md` — pre-existing: changed by the 2026-11-15 adoption round, unchanged by this disposition
- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze.md` — pre-existing: changed by the 2026-11-15 adoption round, unchanged by this disposition

### Terminal disposition verification — 2026-11-16

These checks first ran after the five edits were applied at `2026-11-16T10:42:29Z`. They ran again after the five task checkboxes above were reconciled and this subsection was appended. Both runs passed.

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md --base ebd3f76dc0b320d455917c593ff86526b58d0c77`: passed with “Story artifact validation passed.” Before this round's edits, the same command failed only on File List entries with no matching change against HEAD. This round's actual edits resolved four of them, and the five 2026-11-15 planning paths are labelled pre-existing in this round's File List.
- `git diff --check`: passed with no whitespace errors.
- Story 16.1 SHA-256: `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`, unchanged.
- Disposable read-only assertions, run as `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -I <scratch checker>` from outside the repository, all passed:
  - Scope: exactly these five paths are modified, unstaged, all under `_bmad-output/implementation-artifacts/`, with no untracked files. Story 16.1, Story 16.2 and `_bmad-output/initiative-frontcomposer/` are untouched.
  - Repository state: HEAD and local `main` are still `ebd3f76dc0b320d455917c593ff86526b58d0c77`, and the checkout is still `main`. Nothing is staged. The `git ls-files -s` listing is byte-identical to the pre-edit listing, and all nine index gitlinks equal HEAD's.
  - HEAD-byte preservation, comparing checked-out bytes from `git cat-file --filters`: in the procedure, context and ledger, the HEAD bytes are an unchanged prefix and content is only appended. In the spec, the HEAD bytes are an unchanged prefix apart from the parent-set frontmatter `review_loop_iteration`. Every byte of the parent's handoff is preserved apart from the five `- [ ]` → `- [x]` reconciliations in its task list, and the frontmatter equals the parent-set pre-edit frontmatter.
  - Sprint: exactly two lines are added, the dated comment between the 16.2 and 16.3 rows and the pointer line directly after the trailing Epic 16 block's last line. Exactly two lines are replaced, the header `last_updated` (`2026-11-15` → `2026-11-16`) and the body `last_updated` (`11-16-2026 07:41` → `11-16-2026 10:42`), each in its existing format. The parsed YAML equals HEAD except `last_updated`, with `epic-16` in-progress, 16.1 done, 16.2 done and 16.3 in-progress.
  - Format and links: all five files are CRLF-only with final newlines, and the added text has no trailing whitespace. The added text contains 15 relative Markdown links (raw count), to 8 unique targets (unique count); every file and anchor resolves. The sprint comment's spec anchor also resolves.
  - Content: the spec disposition quotes both selected options and the parent-authored summary, corrects the summary for M, C and R, cites the full SHAs and run IDs listed above, and keeps the example direction as input only. It repeats none of the overclaims or the false release-timing fact that review loop 1 corrected. The procedure, context and ledger additions carry their required headings, links and states, and the ledger addition has exactly one `source_spec`/`summary`/`evidence` entry.

No runtime code changed, so no tests were added or run. This build made no remote call, workflow dispatch, capture, staging, commit or push.

**Review-fix pass.** After the coordinator's review, only this round's appended text was corrected, as of `2026-11-16T11:03:16Z`. The fixes scope the durability wording to this build and name its closing step, reporter and conversation; record the Git-interpretation recording slot; restate the four-working-hour rule and closure outcomes; add the parent-observed correct-course inputs; and use “at least until” for M's drift time. The two sprint comments now state the durability condition. Git commands were excluded for this pass, so the validator, `git diff --check` and the Git-based assertions above were not rerun; the parent runs full verification. A disposable non-Git check against the pre-round copies passed: every pre-round byte is preserved with the same exceptions as above plus the parent's later frontmatter `status` review-state change, all five files are CRLF-only with final newlines and no trailing whitespace in added text, the sprint YAML equals the pre-round copy except `last_updated`, and Story 16.1's SHA-256 is unchanged. The added text now contains 19 relative Markdown links (raw count) to 11 unique targets, all resolving.


## Review Triage Log — terminal disposition review loop 2

All three layers returned before triage:
- Blind Hunter: floor 8, 18 findings.
- Edge Case Hunter: 13 findings.
- Verification Gap: no gaps, and one other finding.

The reviewed content was the re-derived delta from HEAD `ebd3f76dc0b320d455917c593ff86526b58d0c77`. Rows matching a loop-1 row at the same location with the same claim are marked carried. The parent verified every other claim read-only before rendering its verdict.

| Finding | Verdict and route | Verified evidence |
|---|---|---|
| TD2-BH-1 | medium; patch (G10) | The added “uncommitted” and “working tree” sentences have no time scope, so they become false inside the commit that carries them. No closing step or reporter was named. |
| TD2-BH-2 | low; patch (G10) | The durability fallback named “the owner decision conversation” without a handle. This disposition's conversation is Claude Code session `f1c496f3-d5c9-4e70-9e18-2c6ba8cc8d69`, not the earlier thread `01a1e169-527e-7800-bc63-aa56bca0b1eb`. |
| TD2-BH-3 | low; patch (G11) | The approved rule's bounded-disposition options include “request an explicit planning amendment”, which is bounded by its closure event. No time bound was supplied for the amendment, and the non-adopted procedure's “bounded due” suggestion stays unmet; the records now say so. |
| TD2-BH-4 | medium; patch (G11) | PRD line 40, architecture line 398 and epics line 4059 require a disposition within four working hours of drift, missing authority, failed qualification, timeout or lineage conflict. The added claim that the rule “concerned the now-ended M drift handling” misstated an approved rule. That phrase came from the handoff, and the records now correct it. |
| TD2-BH-5 | medium; patch (G12) | `git ls-tree` shows that C, `902fe13f…`, R, M, `11c8377a…`, `51d13970…` and `fb454047…` all select EventStore `fdb59895…` and Builds `73e60af8…`, with no root preset. Only the FrontComposer commit changed until `33e71036…`, a key input for the correct course that the records omitted. |
| TD2-BH-6 | low; patch (G12) | Both later tuple moves were `/pushall` gitlink syncs. The reflog shows `c6233bda…` committed at 08:47:45Z while the owner question was open, and the 08:44Z ListAgents read did not show it. |
| TD2-BH-7 | low; patch (G13) | “Until 05:01:35Z” used a commit time as the drift time. Push Quality 43807619578 was created at 05:01:57Z, so the records now say “at least until”, consistent with LP-BH-1. |
| TD2-BH-8 | low; patch (G12) | Sprint action items E11R-AI-1 (open, gate G-3) and E12R-AI-2 (in-progress, “stop bundling pinned-submodule gitlink bumps”) exist and are relevant, but the records did not link them. |
| TD2-BH-9 | low; rejected (carried TD-BH-1) | carried — the frontmatter `status: 'in-review'` is step 4's transient state. The verification claim was true when it ran, and the parent restores `in-progress` after review. |
| TD2-BH-10 | low; patch (G12) | Diffing Builds `73e60af8…`→`801f268c…` also shows OpenAPI-pair gating, Folders 1.4.0→2.0.0 and a new SDK42 McpCli 2.0.1 pin. The records described only the EventStore lines. |
| TD2-BH-11 | low; patch (G13) | The no-ref claim did not name the ref and could not speak for `origin`. The parent's `git ls-remote origin` at 10:56:43Z returned no `refs/heads/docs/epic-16-b34be924-records`. |
| TD2-BH-12 | low; rejected (carried TD-BH-6) | carried — same banner location and the same “reads as executable” claim. A top-of-file pointer would break the append-only prefix. |
| TD2-BH-13 | low; patch (G10) | The two added sprint comments omitted the 17:27:10Z durability condition. |
| TD2-BH-14 | low; rejected | The validator merges same-named File List and Triage Log sections by design, and earlier rounds already use the same pattern. The duplicate planning paths are explicitly labelled pre-existing, and renaming the headings would rewrite preserved structure for an unlikely harm. |
| TD2-BH-15 | low; patch (G13) | The ledger evidence attributed the deadline's expiry to the missing preconditions; it is the capture that never ran. The summary also omitted the scope requirement and G-8. |
| TD2-BH-16 | low; patch (G11) | “Unmet within the two-hour window” framed M as a window-length problem. The preconditions were required before step 1 and were still unsupplied at the receipt. |
| TD2-BH-17 | low; patch (G10) | The Git interpretation had no slot for recording the user's confirmation and no fallback if the user disagrees. |
| TD2-BH-18 | low; rejected | The loop-1 triage rows quote each corrected wording. Scratchpad copies are non-durable by nature, so a path would add nothing durable, and the fix would edit this build's change log. |
| TD2-ECH-1 | medium; patch (G10) | Same root cause as TD2-BH-1. |
| TD2-ECH-2 | medium; patch (G10) | No reporter, and the validity of the disposition, was defined if durability fails. The disposition is made and preserved in the session either way; jpiquot reports any durability blocker there. |
| TD2-ECH-3 | low; patch (G10) | Same root cause as TD2-BH-17. |
| TD2-ECH-4 | false; rejected | Commit-subject classification (unmapped/interleaved) runs only in `--candidate` mode, at `eng/validate-story-artifacts.py:1540`. The recorded `--base` command never classifies subjects. |
| TD2-ECH-5 | low; patch (G14) | Only the effect of a rejection was stated. The records now say adopted provisions govern on approval, and that withdrawal or revision, which the owner did not address, leaves the item open. |
| TD2-ECH-6 | low; patch (G14) | “Until closure, no fresh attempt is scheduled” could read as a new bar. The records now describe it as the current state, with provision 5's explicit schedule still available. |
| TD2-ECH-7 | low; patch (G12) | `git diff-tree` shows seven further gitlink moves at `33e71036…` and two at `c6233bda…` (Memories, Platform), which the records did not list. |
| TD2-ECH-8 | low; patch (G12) | `deps.local.props` sets `HexalithEventStoreFromSource` to true and `deps.nuget.props` to false, so the SDK42 4.2.0 view applies only outside source mode. |
| TD2-ECH-9 | false; rejected | The reflog shows the checkout moved to `main` at 08:47:49Z and the merge landed at 08:48:14Z. The blocking question returned just before the parent's 10:10:24Z clock read, so the answer post-dates the merge. |
| TD2-ECH-10 | low; rejected (carried TD-BH-1) | carried — transient review status. |
| TD2-ECH-11 | medium; patch (G11) | Same root cause as TD2-BH-4. |
| TD2-ECH-12 | low; patch (G10) | “Received at 10:10:24Z” read as an exact instant. It is the first clock read after receipt, so the records now say “received by”. |
| TD2-ECH-13 | low; patch (G10) | Same root cause as TD2-BH-13. |
| TD2-VG-O1 | low; rejected (carried TD-VG-O1) | carried — the parent restores `in-progress` before presenting, and leaves any Git action to the user. |

Grouping after the individual verdicts:
- **G10:** durability scope, reporter, handle and Git fallback.
- **G11:** the approved four-working-hour rule and the precondition framing.
- **G12:** correct-course inputs (unchanged runtime triple, `/pushall` syncs, other gitlinks, full catalog change, build-mode gating, action items).
- **G13:** timing and wording precision.
- **G14:** closure semantics.

No group's cause lies inside the frozen block, and each fix replaces or adds prose without changing a decision. They therefore route to patch, sent once to the same implementation agent. The handoff wording these records refine — the four-working-hour sentence, “within the two-hour window” and “Until closure, no fresh attempt is scheduled” — is superseded by the corrected records. The parent verified the patched tree as recorded below. No item is deferred.

### Parent verification after review loop 2 — 2026-11-16

The parent applied one direct correction, to the sprint 16-3 row comment added this round. The comment said “M expired while still main because its preconditions were never supplied”, the same causal slip as TD2-BH-15; it now says the capture never ran for lack of preconditions and the deadline expired while M was still main.

The parent then ran these checks on the patched tree at `2026-11-16T11:03:50Z` and repeated them after this section was appended. All passed:

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md --base ebd3f76dc0b320d455917c593ff86526b58d0c77` printed “Story artifact validation passed.”, with no task-section notices.
- `git diff --check` passed.
- Story 16.1's SHA-256 is still `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`.
- HEAD is still `ebd3f76dc0b320d455917c593ff86526b58d0c77` and nothing is staged. The index gitlink entries equal HEAD's.
- Exactly the five files under `_bmad-output/implementation-artifacts/` are modified. All five are CRLF-only with a final CRLF.
- The parsed `../../../archive-v6/sprint-status.yaml` equals HEAD apart from `last_updated`: `epic-16` and 16.3 are in-progress, 16.1 and 16.2 done.

The patched records were read against each fix instruction. No runtime code changed and no test was added. This build made no Git mutation and no workflow dispatch; its only remote operations were the parent's read-only GitHub and `ls-remote` observations.

## Git-target confirmation — 2026-11-16

**Receipt observation.** `2026-11-16T11:49:32Z` is the parent's first UTC clock read after the answer arrived; it is not an authoring time. jpiquot answered the parent's completion summary with “1 yes;”. That summary's item 1 asked jpiquot to confirm the parent's interpretation of the earlier “Current branch, no commit” answer, recorded in the [M terminal disposition](#m-terminal-disposition--2026-11-16): workspace `/pushall` had merged `docs/story-16-2-not-invoked` into main as `ebd3f76dc0b320d455917c593ff86526b58d0c77` at `2026-11-16T08:48:14Z`, so the interpretation applies that answer to the `main` working tree. The answer **confirms** the interpretation. The trailing “;” supplied nothing further. Item 2 was informational, and nothing else is inferred.

**Scope.** The confirmation authorizes no staging, commit or push. The durability condition in the M terminal disposition is unchanged: the first commit carrying these records that is reachable on `origin` closes it. If no such commit is reachable by `2026-11-16T17:27:10Z`, jpiquot as Release Owner reports missing repository durability as the remaining blocker in Claude Code session `f1c496f3-d5c9-4e70-9e18-2c6ba8cc8d69`.

**Observation at that read.** Local `main` and HEAD are `ebd3f76d…`, with exactly the five record files modified and uncommitted. Remote-tracking `origin/main` is `9ea805dc7bbdf048b282e66e94115add295099a3`, two commits later: `a03ee98a…` “fix: align dependency seals and finite mutation inventory” and `9ea805dc…` “docs: activate repaired dependency source seal”. Neither touches the five record files, and neither moves the EventStore or Builds gitlink. Any later commit of these records must integrate with that newer main before it can reach `origin`; this build performs none of that.

**Git target: confirmed (main working tree) · Durability: open until a commit reaches `origin` · Story 16.3 in-progress · G-3 open**

## Candidate-identity planning adoption — 2026-11-16

**Actual answer:** “approve”, in response to the complete [2026-11-16 sprint change proposal](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md) and explicit three-capacity approval request. **Signer:** Jérôme Piquot (`jpiquot`/Administrator), separately as Product Owner, Architect and Release Owner. The [owning planning receipt](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#planning-approval-receipt--2026-11-16) records the decisions and their scope. The first post-answer UTC clock read was `2026-11-16T12:23:13Z`; this is the receipt observation, not a supplied authoring timestamp. No migration or operational permission is inferred from this planning answer.

Option A and §§3.1–3.5 are now adopted prospectively: keep exact tested FrontComposer/EventStore/Builds/catalog approval, store owning capture and decisions on a separately authorized same-repository record ref, and complete actual readiness before qualification starts. T is a future candidate, Q/S/F its durable record commits; none is selected here. The EventStore/Builds/catalog triple alone and a material-content/documentation-descendant exemption are unadopted alternatives. Human Release Owner review compares live main/dispatch/checkout T, committed selections and exact evidence/receipts alongside unchanged automated release controls. No G-3 receipt parser or new workflow input is claimed.

The two causes remain separate. C and R were superseded by their own record lineage. M's capture never ran because candidate-specific admission/schedule, the complete writer roster/dated acknowledgments and record-ref Git authority were never supplied; its deadline expired while M was still main. The new rule addresses storage and readiness separately. All historical evidence, accepted C engineering capture/D1 exception, validity assessments, limitations and deadlines remain intact. C's received migration statements stay nonoperative; R/M receive no capture, receipt or review. The M procedure stays ended, was never executed and must not be executed.

### Prospective acceptance under the approved rule

**Given** an actual approved planning rule but missing execution prerequisites, **when** readiness is assessed, **then** keep 16.3 in-progress and G-3 open and do not start qualification. **Given** all preflight rows are durably satisfied, a separately authorized schedule may start one future attempt. **Given** T's complete timely capture and three actual approvals, **when** Q/S/F are durably reachable within the window and final main/time rechecks pass, **then** human governance may recognize G-3 only for exact T. Every record stays off main through T consumption. Any failure, rejection, expiry or drift preserves history, keeps current-release G-3 open and routes to the named bounded disposition. Story 16.2 retains its done/not-invoked state and conditional reopening rule.

The approved preflight includes the exact candidate/push sequence, actual schedule, main-writer/automation scope and dated acknowledgments (including `/pushall`), authorized durable storage/Git actions, capture/decision capacity and a supplied working calendar. Retain the at-most-24-hour qualification window, two-hour durable-capture cadence from last required same-attempt success, overall Quality and independent exact push CI/Quality, three durable receipts/final review by window end, four-working-hour disposition, hold termination and retention under the proposal. A stable main, green run or earlier owner attestation is insufficient. Source execution still proves no package-mode runtime compatibility.

**Closure and next action:** the candidate-identity correct-course decision action closes with the actual planning approval. The approved documentation adoption is applied. jpiquot as Release Owner with Architect owns completing §3.2 preflight with the actual workspace automation and repository/Git owners before any separately authorized future schedule. No candidate, ref name, schedule, calendar, acknowledgment or operational authorization is supplied by this answer. Missing prerequisites remain blocking, with no new due date assigned here. Epic 17's final Product readiness continues waiting on G-3; G-8's halt and all separate gates remain independent.

**16.1 done; 16.2 done as not invoked; 16.3 and Epic 16 in-progress; G-3 open.** This planning adoption is recorded in the main working tree under the already confirmed no-commit scope. It performs no staging, commit, push, branch, workflow dispatch, qualification, coordination contact or automation suspension. Prior durability conditions are not renewed or claimed satisfied by this record.

## Tasks & Acceptance — approved planning adoption

- [x] Record the actual three-capacity planning approval in the 2026-11-16 proposal, preserving its prepared text and limiting approval to planning.
- [x] Append the approved P1–P4 resolutions to PRD, architecture, epics and this owning spec without editing frozen intent or any Story 16.1 bytes.
- [x] Append P5 cross-references to both 2026-11-15 proposals and the ended M procedure; refresh Epic 16 context from the adopted sources.
- [x] Apply P6 ledger/sprint tracking and E11R-AI-1 clarification, keeping E11R-AI-1 open, E12R-AI-2 in-progress and all epic/story semantic states unchanged.
- [x] Preserve the P7 runtime/release/dependency/gitlink boundaries; no operational execution or new qualification occurs.

## File List

Approved planning adoption — 2026-11-16; these are this round's changed paths.

- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md`
- `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md`
- `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epics.md`
- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md`
- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/legacy-evidence/epic-16-lineage-procedure-2026-11-15.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`

## Verification — approved planning adoption

The owning-story command `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md --base f26304dabf7153c7075fa8c4a82dc8fc537c5ed0` passed with “Story artifact validation passed.” The global command `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py` and `git diff --check` also passed. The new File List heading was corrected to the validator's exact recognized form after the first run reported the new proposal as unlisted.

Disposable read-only assertions under `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -` passed: exact 11-path adoption scope under `_bmad-output/`; nine tracked Markdown files append-only from HEAD; prepared proposal preserved except approved status/decision plus append; all historical sprint comments retained; parsed YAML differs only in `last_updated` and approved E11R-AI-1 action wording, with every status and E12R-AI-2 action unchanged. The tuple-freeze addition was moved after its final historical paragraph when the first prefix check detected its placement. An initial scratch-checker assumption that every YAML action has an `id` was corrected without changing repository data.

Story 16.1 and 16.2 remain byte-identical to HEAD; the Story 16.1 SHA-256 is `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`. This spec's entire HEAD prefix, including frozen intent and frontmatter workflow fields, is preserved. CRLF/final newlines/new-text whitespace and all 18 added relative links (6 unique target/anchor pairs) pass. HEAD/main remain `f26304dabf7153c7075fa8c4a82dc8fc537c5ed0`, index/nine gitlinks are unchanged and nothing is staged. No runtime test, remote read, contact, Git mutation, workflow dispatch or qualification occurred. **Planning adoption complete; execution prerequisites remain open; Story 16.3 in-progress; G-3 open.**


## Delegated prospective preflight — 2026-11-16

**Instruction and scope.** The user answered the request for execution details with “supply them yourself”. The first post-answer clock observation was `2026-11-16T14:02:23Z`, not a supplied authoring timestamp. This authorizes selecting and preparing concrete choices here. It supplies no individual writer acknowledgment, future availability confirmation, migration decision or new publication permission. Preserve the previously confirmed no-staging/no-commit/no-push execution scope. No further generic request for the user to design this preflight is needed.

This section is the concrete prospective handoff under the [approved §§3.2–3.5](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification). **Readiness: no-go.** The choices below are selected for preparation; appointments, holds and Git operations are not represented as performed. Nothing schedules a background job or starts qualification. Missing real-world receipts remain explicit rather than being signed by an agent on another owner's behalf.

### Candidate and push sequence

Local HEAD/main and local `origin/main` were observed at `bc9dbedc6141b750ca92f01b40ac840dc2066704`, with a clean checkout. This is local remote-tracking evidence, not a fresh live-main read. The already-pushed revision's runs cannot satisfy prospective admission.

Choose the following exact **planned, uncreated** commit as T: `ffb75718c02dafd9b7f0ae777e937d34893962da`. Its object ID was calculated with `git hash-object -t commit --stdin`, without `-w`; no commit object, ref or signature was created. This is a reproducible planned identity, not an existing or qualified candidate. Its complete UTF-8 commit payload, with LF lines and a final LF, is:

```text
tree c8aa041081065627e8320bb7dfd99f5950b92a10
parent bc9dbedc6141b750ca92f01b40ac840dc2066704
author Jérôme Piquot <jpiquot@itaneo.com> 1794837958 +0000
committer Jérôme Piquot <jpiquot@itaneo.com> 1794837958 +0000

chore(16.3): prepare prospective runtime qualification
```

The author/committer fields use the repository's current configured identity and a fixed preparation timestamp, `2026-11-16T14:05:58Z`; they are proposed Git metadata, not a human signature or decision. T has the exact tree of the observed base, with no source or dependency change. Its tree selects EventStore `97c02f7bf99a694528a2b15f0b3b0a6e5fb10e9d`, Builds `65fd22f37b9fad64b595841923cdbe050563ab99` and default EventStore `5.1.1`, with no root preset. The committed catalog also retains conditional SDK42/package-mode `4.2.0`; the future capture must evaluate actual contexts. No package-runtime compatibility is asserted.

Proposed order, executable only after all readiness and separate operational authority are established:

1. Verify live main is still the exact base, required source/dependency work is complete and the existing seal protocol needs no new source transition. If prerequisite work changes the tree or main advances, stop this plan; never silently replace T. G-8 and all independent release-blocking work remain unresolved unless their own evidence says otherwise.
2. After actual Git authorization, materialize the exact planned T object; verify its full SHA. Create the record worktree/ref based on T. Because T has the base tree, carry the full new preparation additions in this owning 16.3 spec, Epic 16 context, deferred ledger and sprint records onto that separately authorized record ref, preserving all historical content. Store the actual preflight receipts alongside those additions and make the complete preparation and receipts durably reachable before the window starts. None of these records is integrated into main. Inspect live branch existence, rules and triggers before any push.
3. Immediately before the named start, verify coverage, appointments, storage and live main again. Run the required successful `python3 references/Hexalith.Builds/check.py` before each proposed push, without weakening any gate. Immediately after window start, perform one ordinary fast-forward push of T to main; no seal transition is presently proposed. Immediately after that push and before admitting either qualifying run, verify live `refs/heads/main` equals planned T; stop on mismatch. If a seal transition is required, stop and prepare its exact sequence separately.
4. Admit only the first push-event runs of the committed `.github/workflows/ci.yml` and `.github/workflows/quality.yml` at exact T, for `refs/heads/main`, full candidate SHA T and attempt 1, created by that future push. Verify each run's workflow identity against those exact committed paths at T alongside its push event, main ref, full SHA and attempt. No old-base run, manual dispatch, rerun, failed-run replacement or C/R/M result qualifies. Record actual run IDs and primary attempt at execution; none exists for planned T now. Require successful overall CI/Quality and every required same-attempt step. Duplicate/ambiguous success or a failed/mismatched run ends the attempt.
5. Append capture Q in owning Story 16.1 on the record ref; validate, commit, push and verify immutable reachability by `min(last required Quality-step success + 2 hours, window end)`. Obtain the three actual role decisions citing Q and T; store S and actual final review F on that ref by window end. Resolve immutable links after each commit, then recheck live main/UTC after F. Prohibit merge, cherry-pick, auto-sync and any other integration of preflight/Q/S/F records onto main until T consumption, even if the qualification hold has ended. Keep those records durably reachable in this same repository afterwards until a separately authorized preservation disposition verifies another durable same-repository reference to every record. No publication follows this preparation.

**Terminal handling.** On any failure, rejection, expiry, drift, unmet cutoff or record-storage failure, preserve all accumulated records, keep G-3 open and end the hold. Record the actual terminal blocker and next owner action in the owning 16.3 spec and its context/ledger/sprint records on the authorized record ref when reachable, and obtain the named jpiquot Release Owner/Architect disposition by the already selected incident due rule below. If record storage is unavailable, preserve locally available records and any still-reachable committed records, report the storage and durability blocker in the existing decision channel, and do not claim unreachable storage is durable. No automatic retry, renewed deadline or substitute evidence follows.

### Selected operating choices

| Item | Concrete selection | Actual readiness limitation |
| --- | --- | --- |
| Qualification window | `2026-11-17T08:00:00Z`–`2026-11-17T16:00:00Z` (09:00–17:00 Europe/Paris), eight hours; complete durable preflight by 07:45Z. | Prospective chosen slot; no timer, workflow, booking or confirmed attendance. If readiness is incomplete at 07:45Z, no attempt starts and this slot lapses without renewal. |
| Capture capacity | Codex prepares records and validation; jpiquot as FrontComposer maintainer with Architect involvement reviews capture, with a 09:30Z review target and continuous deadline monitoring. | Availability and actual delegation for runtime/Git execution must be established. The two-hour deadline overrides the appointment; if the result is late or a reviewer unavailable, stop. |
| Role appointments | jpiquot separately as EventStore maintainer at 10:30Z, FrontComposer maintainer at 10:45Z and Release Owner at 11:00Z; final review target 11:30Z. | Previously confirmed roles are reused, but these are proposed appointments, not accepted calendar events or decisions. Evidence must exist first; absent capacity is no-go. All durable decisions/review remain capped at 16:00Z. |
| Record ref | `refs/heads/docs/epic-16-ffb75718-records` in `origin`, repository `Hexalith/Hexalith.FrontComposer`. | Exact chosen new name; local/remote collision and repository-rule checks still required. It has not been created or pushed. Do not reuse M's ref. |
| Persistent isolated worktree | `/home/administrator/projects/hexalith/.frontcomposer-records/epic-16-ffb75718`, based on T. | Chosen persistent destination, outside disposable TMPDIR; creation is unperformed. Disposable tests still use `run-with-temp`. |
| Requested Git scope | Create planned T and the named isolated record ref/worktree; commit only owning 16.1/16.3, Epic 16 context, deferred ledger and sprint records; ordinary fast-forward pushes of exact T/main and that record ref only. Proposed operator/retention owner: jpiquot; Codex may execute only under actual scoped authority. | This is the concrete authorization scope prepared for the repository/Git owner, not a self-issued permission receipt. No force push, merge, deletion, dependency/gitlink update, workflow edit or publication is included. Existing no-commit scope remains in force. |
| Retention | jpiquot owns retaining preflight/Q/S/F in this same repository through and after consumption; no deletion until a separately authorized preservation disposition verifies another durable reference to every record. | Proposed responsibility; repository ownership/remit and accepted retention responsibility must be real, not inferred from migration roles. |
| Decision channel | This current owner conversation, Codex thread `01a1e495-7a17-7bf1-992e-92a6b748a87e`, with durable records in the owning 16.3 spec on the chosen ref. | This identifies an existing actual channel; it sends no message to another session. |
| Working calendar | Choose Monday–Friday 09:00–17:00, Europe/Paris, for this future attempt only; incident owner jpiquot as Release Owner with Architect involvement. | Agent-selected prospective calendar under the user's delegation, not a claim about historical working hours or personal availability. |
| Incident due rule | Add four working hours on that calendar from the observed incident, capped at `2026-11-17T16:00:00Z`. Example: incident at 09:00Z is due 13:00Z; incident at 14:00Z is capped at 16:00Z. | At execution, record actual observation/due times. This supplies no retrospective due time or extension of C/R/M deadlines. |

### Writer coverage findings and hold text

The session, worktree, process and local-index observations below belong only to this turn, between the parent's UTC reads `2026-11-16T14:02:23Z` and `2026-11-16T14:05:10Z`. Sources were `mcp__codex_tui.list_threads` with limit 50 (truncated), `list_worktrees` (empty), `read_thread` for the cicd session with `turnLimit=1` (empty/truncated), a `/proc` cwd/comm scan, a read-only `state_5.sqlite` threads id/cwd join, and `git worktree list`. These observed sources supply no acknowledgments and establish no complete writer inventory. Execution requires a fresh, complete inventory of actual FrontComposer-main writers, hosts, sessions/children, processes, humans, apps, scheduled jobs, synchronization and `/pushall`, with actual scope assessments and dated owner acknowledgments before start.

Within that observation interval, the active-session listing returned 50 entries and was truncated; it reported no unavailable hosts/sources, which does not establish completeness. The read-only local session-index query linked these active leads to workspaces:

| Session lead | Workspace | Coverage treatment |
| --- | --- | --- |
| `01a1e495-7a17-7bf1-992e-92a6b748a87e` | frontcomposer | This executor; no main mutation will be performed by this preparation. |
| `01a1e43d-5f43-71a2-a044-14fd8b078f48` | eventstore | Potential workspace/sync influence; no direct FrontComposer-main scope proven. |
| `01a1e499-eeb0-7623-abd9-c16f714fd0e9` | folders | Same scope check required. |
| `01a1e450-5cc6-7b93-94da-9121cc1354c0` | conversations | Same scope check required. |
| `01a1e494-3a92-70f3-8aec-5092e973ca15` | cicd | Potential workflow/sync influence; no hold acknowledgment available from the attempted read. |
| `01a1e4a4-fd45-7bb3-b27b-a21258575ecf` | platform | Potential workspace/sync influence. |
| `01a1e033-c7ef-77f2-9d9c-8549e82613ba` | tenants | Potential workspace/sync influence. |
| `01a1e491-a25f-7533-81a3-642d8f17cf37` | mcpcli | Potential workspace/sync influence. |
| `01a1e433-7040-7171-8290-a83e9b971e68` | agents | Potential workspace/sync influence. |
| `01a1e3e8-b603-76b1-bc31-0061c1ba8da6` | parties | Potential workspace/sync influence. |
| `01a1e4a5-b0fb-7a62-b6e3-49e901e6cebe` | projects | Potential workspace/sync influence. |
| `01a1e4a4-8ffa-76d3-b88b-f2286af166f2` | memories | Potential workspace/sync influence. |

Sibling location alone excludes no session with workspace-wide `/pushall` authority. Assess that scope before excluding it. The local index also contains older unarchived FrontComposer tasks; unarchived does not mean active. The managed-worktree list was empty; local `git worktree list` showed only this main checkout. Local process observation found `lazygit`, `micro`, `codex`, shells and editor/runtime processes with this repository as cwd. They are potential human/editor write surfaces, not proof of writes or owner acknowledgments. Other hosts, human sessions, scheduled jobs and installed apps remain outside this observation's proven coverage.

Tracked workflow inspection at the base shows CI, Quality, Commitlint and CodeQL automatic push triggers restricted to main; Release is manual, its publisher reusable, and Release Evidence push is main plus its recovery-file path. An ordinary push of the proposed record branch therefore does not select these automatic qualification/release triggers. This does not replace live repository-rule/app checks; never open a record-ref PR or manually dispatch from it. Flaky/quarantine governance has write permissions but its checked-in apply paths push proposal branches and open PRs rather than directly updating main. PR merge actors and workspace `/pushall` remain potential main writers; do not suspend unrelated sibling work merely because it exists.

Choose a prospective hold interval `2026-11-17T07:45:00Z`–`2026-11-17T16:00:00Z`, ending earlier at final/terminal disposition, urgent fix or drift. For each actual writer, obtain a dated, retrievable acknowledgment naming its owner, FrontComposer-main write scope, authorized hold action and that interval. Explicitly cover main commits/pushes, dependency/gitlink/catalog/policy changes, PR merges and `/pushall` syncs. The acknowledgment must describe actual owner action; the selected hold text is not evidence that an action occurred. No contact or suspension is performed here.

### Readiness result and acceptance

Prepared choices now replace the need for the user to invent the candidate plan, schedule, ref, locations, appointments or calendar. Remaining no-go evidence is specific: live candidate/integration/rules checks; complete writer/app/job coverage and actual dated acknowledgments; actual reviewer capacity; scoped Git authorization and completed remotely durable record storage. No one is represented as having acknowledged or approved something they did not state. A proposed Git object or appointment cannot satisfy those rows. G-8's independent production halt remains, and source changes needed by any prerequisite invalidate the planned candidate.

Given delegation, when preparing this handoff, then all selectable details above are concrete and reproducible. Given missing actual receipts or an unmaterialized candidate, when assessing execution, then no qualification starts. Given any changed base, required tree change, expired slot or unmet preflight cutoff, then stop without a replacement candidate, automatic retry, deadline renewal or inherited evidence. Given later actual successful capture and decisions, then the approved exact-T/Q/S/F controls still govern. This turn supplies no migration decision; C's three statements remain nonoperative. Story 16.1/16.2 remain done, 16.3/Epic 16 in-progress and G-3 open.

## Tasks & Acceptance — delegated preflight preparation

- [x] Select and record a reproducible planned candidate, exact push ordering, future window, role appointments, record-ref/worktree, retention proposal, decision channel and incident calendar/rule.
- [x] Inspect available session/worktree/process and tracked workflow scope; distinguish observed leads from complete coverage and actual acknowledgments.
- [x] Append preparation pointers to Epic 16 context, deferred work and sprint comments, preserving prior bytes, frozen intent, baseline, story states, code and gitlinks.
- [x] Verify current-round artifact checks, planned commit identity, whitespace, links, CRLF and preservation; record only actual results.

## File List

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`


### Delegated preflight verification — 2026-11-16

The owning artifact command `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md --base f26304dabf7153c7075fa8c4a82dc8fc537c5ed0` passed, as did the global form without `--story`/`--base` and `git diff --check`. That explicit base includes the already committed adoption; separate current-round assertions checked exactly four changed implementation-artifact paths against current HEAD `bc9dbedc6141b750ca92f01b40ac840dc2066704`.

Disposable read-only assertions under `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -` passed: three full Markdown HEAD prefixes preserved; unchanged frozen/prior spec bytes and Stories 16.1/16.2; Story 16.1 SHA-256 still `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`; sprint YAML unchanged except ordinary `last_updated`; CRLF/final newlines; all three added relative links/anchors resolve; HEAD and staged entries unchanged, with no gitlink changes. Rehashing the documented exact LF commit payload produces planned T `ffb75718c02dafd9b7f0ae777e937d34893962da`; `git cat-file -e` confirms that object does not exist. The pinned local commitlint CLI 21.2.4 accepted the exact candidate message using `node_modules/.bin/commitlint --verbose`, reporting zero problems and zero warnings. No bypass or dependency installation was used.

This verifies preparation and preservation only. No runtime code changed, and no runtime test, new test, Git object/ref mutation, push, workflow dispatch, calendar booking, external coordination message, hold/suspension or human migration decision occurred. Actual execution prerequisites remain no-go; 16.3/Epic 16 remain in-progress and G-3 open.


## Review Triage Log — delegated preflight preparation

All three layers completed on the current preparation delta from HEAD `bc9dbedc6141b750ca92f01b40ac840dc2066704`: Blind Hunter floor 6, six findings; Edge Case Hunter returned no findings; Verification Gap returned no gaps. The preserved historical-baseline diff was also generated, but its 54 files include unrelated already committed delivery; this review assesses the four current preparation paths. No unrelated historical source is attributed to this turn.

| Finding | Verdict and route | Verified evidence |
| --- | --- | --- |
| DP-BH-1 | low; patch | Proposed step 3 checks live main before the push, while step 4 does not explicitly check T before admission. Approved §3.3 requires that post-push comparison. Add it directly to the operational handoff. |
| DP-BH-2 | low; patch | Step 4 names CI/Quality without their committed workflow paths. Approved §3.5 requires full workflow identity; bind to `.github/workflows/ci.yml` and `.github/workflows/quality.yml` at T as well as exact event/ref/SHA/attempt. |
| DP-BH-3 | low; patch | The handoff forbids a main record merge but does not explicitly name cherry-pick/automatic synchronization after hold termination. Approved §3.4 keeps every integration path off main through consumption. State that existing retention rule in full. |
| DP-BH-4 | low; patch | The handoff stops on failure and gives a due rule, but omits its terminal-record action. Approved §3.3 already requires a named bounded disposition, retained records and hold termination. Add those existing actions without inventing a decision. |
| DP-BH-5 | low; patch | Planned T has the base tree, so its worktree omits this new uncommitted handoff. Step 2 must explicitly copy the complete preparation additions plus actual receipts onto the record ref before start, preserving histories and keeping them off main. |
| DP-BH-6 | low; patch | Session/process/worktree leads are transient and the prose has no observation boundary/source commands. Cite this turn's read-only tools and local-index query with the actual clock bounds; require a fresh execution-time inventory. |

All are direct corrections to the deliverable operational handoff, preserving the approved rules and frozen requirements. Grouping after the individual verdicts: admission detail (1/2), record lifecycle (3/4/5), observation provenance (6). No requirement changes, new approval, test framework or unrelated deferred item are needed.


### Delegated preflight review completion

The six retained direct handoff corrections are applied: immediate post-push main/T check, committed workflow identities, complete transfer of this preparation to the record ref, all-path record integration prohibition, terminal record/disposition actions including storage failure, and dated observation sources with fresh execution inventory. Edge Case Hunter returned no findings and Verification Gap found no gaps. Nothing is deferred. The final story state remains in-progress because preparation supplies no actual qualification or operative migration approval; no Git action is performed under the generic workflow's completion instructions.


Final parent verification after the six review corrections passed the owning/global artifact validators and whitespace checks, and the disposable preservation/identity/link assertions passed again with the final in-progress state restored. The parent directly read all six patched provisions. A first disposable phrase assertion expected “Immediately after the push”; the handoff correctly says “Immediately after that push”, so the unnecessary phrase check was removed without changing the document. All four current files remain unstaged and code, HEAD, gitlinks, the frozen block and historical bytes remain unchanged. Preparation is complete; actual qualification and migration acceptance remain unperformed.


## Authorized preflight execution and stop — 2026-11-16

**Actual instruction and receipt.** The requesting user invoked `bmad-build 16.3`, accepted the proposed schedule, appointments, calendar and scoped Git plan, and explicitly authorized read-only readiness/live-main/workflow/rule checks, contacting actual writer/session owners including `/pushall`, preparing the exact candidate and isolated record worktree/ref, validated commits and ordinary pushes limited to that ref and the exact planned candidate/main push. The first UTC read after this instruction was `2026-11-16T14:35:53Z`; it is a receipt observation, not a supplied authoring time. Current decision conversation: Codex thread `01a1e4c9-0aad-7c03-ab11-b6b4dd06c3e8`, superseding the earlier handoff's channel for this execution only. This actual operational authorization supersedes the earlier no-commit restriction only within the stated scope. It is no dated writer hold, availability confirmation, retention acceptance or migration decision.

The user required every prerequisite durably complete before `2026-11-17T07:45:00Z`, qualification only at `08:00:00Z` if ready, and a stop with a concrete blocker/accountable next action if main changed, the cutoff passed or any prerequisite could not be satisfied. All other authorized preparation must finish first. No force push, gitlink/workflow change or production release is authorized. No historical deadline or C/R/M evidence is renewed.

### Candidate preservation and actual Git preparation

The first repository inspection found a clean local main at `eddca353d566554af527064925798ec827e07c36`, one commit ahead of live `origin/main` `bc9dbedc6141b750ca92f01b40ac840dc2066704`. The former, with committer metadata `2026-11-16T14:35:53Z`, already stores all four preflight files described as uncommitted in the prior handoff. This build did not create that commit and cannot identify its actor from metadata. Preserve it; do not reset, rebase, move, push or integrate it. This is local divergence and a sync hazard, not an observed remote-main drift. The read-only `git ls-remote origin refs/heads/main refs/heads/docs/epic-16-ffb75718-records`, fetch without submodule recursion, and GitHub branch API all reported live main still at the planned base. The record ref was absent locally and remotely before creation.

The pinned local `node_modules/.bin/commitlint --verbose` accepted the exact candidate message `chore(16.3): prepare prospective runtime qualification`: zero problems and warnings. A disposable `run-with-temp` job rehashed the documented exact LF payload and verified base tree `c8aa041081065627e8320bb7dfd99f5950b92a10`; `git hash-object -t commit -w --stdin` then materialized exactly T `ffb75718c02dafd9b7f0ae777e937d34893962da`. No other candidate was selected. `git worktree add -b docs/epic-16-ffb75718-records /home/administrator/projects/hexalith/.frontcomposer-records/epic-16-ffb75718 ffb75718c02dafd9b7f0ae777e937d34893962da` created the exact persistent worktree/ref based on T. Both actions had completed by `2026-11-16T14:39:17Z`.

The four complete current files (this spec, Epic 16 context, deferred ledger and sprint status) were copied byte-for-byte from the original checkout to that worktree. Every new record in this execution belongs there. T retains its base tree and EventStore `97c02f7bf99a694528a2b15f0b3b0a6e5fb10e9d`, Builds `65fd22f37b9fad64b595841923cdbe050563ab99`, default EventStore `5.1.1`, conditional package SDK42 `4.2.0`, and absent root preset. No gitlink, dependency, source, workflow or seal transition was made. Main was not changed by this build.

### Mandatory pre-push failure and terminal operator stop

The actual command from the original module root was:

```bash
run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 references/Hexalith.Builds/check.py
```

It exited **1** with `/home/administrator/projects/hexalith/frontcomposer/.github/hexalith-ci.json: [Errno 2] No such file or directory: '/home/administrator/projects/hexalith/frontcomposer/.github/hexalith-ci.json'`. The first post-failure UTC read was `2026-11-16T14:39:17Z`. This is an observed prerequisite failure before the future cutoff, not a cutoff expiry or failed qualification run.

The same failure was independently reproduced at exact T in a disposable workspace: under `run-with-temp bash -s`, clone the module locally with `--shared --no-checkout`, set its origin to the canonical GitHub repository, detach at T, clone only the root-declared Builds repository locally with `--shared --no-checkout`, detach Builds at its exact pin, then run `PYTHONDONTWRITEBYTECODE=1 python3 references/Hexalith.Builds/check.py` from the temporary module root. Exit **1**: `/tmp/hexalith-job.MZpxJ5Y3/candidate/.github/hexalith-ci.json: [Errno 2] No such file or directory`. The wrapper supplied that private TMPDIR and removed it after completion; no nested submodule was initialized. The second command completed before the subsequent preparation below. Adding the missing CiCd-owned configuration would change the frozen candidate tree and requires separate authority; it is not an authorized repair here.

The baseline requires a successful `python3 references/Hexalith.Builds/check.py` before **every push**, including a record ref. Therefore this build stops qualification and all pushes; no remote record durability can be claimed. Local validated commits remain authorized and will preserve preparation on the selected local ref. No workflow, candidate push, capture Q, role receipt S, final review F, runtime test or release occurred. No background qualification timer is installed. The November 17 slot must not start or automatically retry. Story 16.1/16.2 remain done, 16.3/Epic 16 in-progress and G-3 open; G-8 remains independent.

**Accountable next action.** At `2026-11-16 14:39 UTC`, CiCd owner/session `01a1e494-3a92-70f3-8aec-5092e973ca15` acknowledged: `.github/hexalith-ci.json` and the delivered Builds perimeter belong to CiCd; the missing-config check blocks every FrontComposer push including record refs. Its current story authorizes only Commons/PolymorphicSerializations and cannot extend their pre-adoption exception to FrontComposer. Its bounded routing is to preserve local candidate/evidence and obtain jpiquot's separately authorized CiCd adoption/compatibility decision, with no leaf edit, check bypass, credential switch or push. The acknowledgment explicitly relies on this build's exact-tree check rather than claiming independent verification.

jpiquot as Release Owner with Architect involvement must record the actual bounded stop/corrective disposition in this current decision conversation, route the exact pin/config mismatch to CiCd ownership, and accept or revise the concrete next action. This build's observed operator stop is not a human migration rejection or owner disposition. Using the accepted Monday–Friday 09:00–17:00 Europe/Paris calendar and the `14:39:17Z` post-failure incident observation, four working hours end at **`2026-11-17T10:39:17Z`** (before the selected `16:00Z` cap). Original historical deadlines and the `07:45Z` preflight cutoff are unchanged. Preserve local records and any already reachable history; report missing new-record durability now in this decision channel. No repair, replacement T, renewed schedule or resumed attempt is implied.

### Actual writer contacts and bounded acknowledgments

The current `list_threads(limit=50)` response is truncated; a request for 200 was refused because the tool accepts only 1–50. Managed worktree attachments were empty. Read-only local session-index joins identified the current execution and prior FrontComposer parent/child lineage, while `/proc` cwd/comm observation identified human/editor shells, `lazygit`, `micro` and Codex. These are leads, not complete coverage. Other hosts, children not disclosed by their owners, humans, installed apps and scheduled jobs remain outside proven coverage. Current-user crontab is absent; visible system timers do not establish absence of other jobs.

The following are **actual received statements**, retrievable by source thread ID. Each is dated 2026-11-16 UTC by its sender, covers only that owner's task/children/jobs, explicitly excludes global/human coverage, and either enforces abstention or reports no actual FrontComposer-main writer scope for `2026-11-17T07:45:00Z`–`16:00:00Z`. The requested hold included main commits/pushes, dependency/gitlink/catalog/policy edits, PR merges and `/pushall`; it ends earlier on terminal disposition, drift or urgent fix. No wider suspension or acknowledgment is inferred.

| Source thread / owner scope | Sender UTC date/time | Actual bounded action and limits |
| --- | --- | --- |
| `01a1e4a5-b0fb-7a62-b6e3-49e901e6cebe`, Projects 6.7 | 14:37:49Z | No FrontComposer writer; sole implementation child notified, builds/Dapr jobs private; parent/child abstain from FrontComposer and `/pushall`. |
| `01a1e4c2-4140-7270-8854-2f7929183cfb`, Folders 1.17 | 14:37:54Z | Diagnostic-only task and two read-only children; no writer/job/host; enforces no FrontComposer or `/pushall` initiation. |
| `01a1e4c8-7606-74c1-9660-752b02872e1a`, AI.Tools | 14:37:49Z | Standalone AI.Tools scope only, no FrontComposer children/jobs/hosts; enforces session abstention, no scheduled sync. |
| `01a1e4a4-8ffa-76d3-b88b-f2286af166f2`, Memories | 14:38:01Z | Writes only Memories; children finished; no FrontComposer writer/job/host or `/pushall`; enforces task exclusion. |
| `01a1e4c6-b44b-7bc2-80b6-716e30875aa2`, retained CI review | 14:37:55Z | Review scope forbids owner Git/remotes, no children/hosts, disposable jobs complete; enforces exclusion in continuations. |
| `01a1e4a4-fd45-7bb3-b27b-a21258575ecf`, EventStore 3.19 | 14:37:53Z | Only EventStore construction; implementation/review children confined there and disposable copies; enforces no FrontComposer or `/pushall`. |
| `01a1e4c6-7f0e-7d43-9083-b0825bb1ec88`, retained evidence review | 14:38:02Z | Three read-only reviewers, isolated tests, Tenants-local evidence; no FrontComposer writer or `/pushall`. |
| `01a1e43d-5f43-71a2-a044-14fd8b078f48`, EventStore 9.2 | 14:37:57Z | Scope forbids Git/remote/dependency writes, children finished; source copies read-only/private; enforces exclusion. |
| `01a1e450-5cc6-7b93-94da-9121cc1354c0`, Conversations | 14:37:58Z | Tooling/tests only, children/jobs finished, no FrontComposer writer/host; enforces task/child exclusion. |
| `01a1e495-7a17-7bf1-992e-92a6b748a87e`, prior FrontComposer parent | 14:38:08Z | Enforces hold on its own workspace actions/children; all children returned and no background job or `/pushall` remains; did not create local eddca353 commit. |
| `01a1e491-a25f-7533-81a3-642d8f17cf37`, McpCli 5.10 | 14:38:43Z | McpCli packet and ChatBot/Memories README scope; no FrontComposer writer/children/jobs/hosts; stops scope expansion for coordination. |
| `01a1e3e8-b603-76b1-bc31-0061c1ba8da6`, Parties | 14:38:58Z | Only Parties publication; sole active child instructed to keep FrontComposer read-only and prohibit `/pushall`; parent enforces that exclusion. |
| `01a1e494-3a92-70f3-8aec-5092e973ca15`, CiCd | 14:39 UTC (minute precision supplied) | No FrontComposer writer/merge/workflow or `/pushall` job; bounded local diagnostic job and prospective observer limited to CiCd/Builds/Commons/PolymorphicSerializations; enforces task/job abstention. |

The Agents task `01a1e433-7040-7171-8290-a83e9b971e68` and older workspace sync/push lead `01a1e038-b2f9-7831-9b9d-be983eedb85e` were also contacted. Their actual acknowledgment is not claimed until received. Current executor/its implementation and review children remain confined to this isolated record worktree; parent performs the separately authorized candidate/ref/local-commit actions, never main or `/pushall`. Human/editor/wider automation controls cannot be signed by an agent.

The GitHub collaborator API returned admin/push accounts `jpiquot` and `tinouit`. `tinouit`'s public profile supplies no name; no identity mapping is invented. A structured GitHub issue contact addressed to these accounts was attempted but **refused with HTTP 403, Resource not accessible by integration**; no issue was created. No credential switching/retry/broader access was used. The current owner was separately asked in this actual conversation for dated human/editor/other-host/app/job/`/pushall` scope and hold action, actual review/decision capacity and retention acceptance. No answer is fabricated. Authorization to contact and accepted appointments do not answer that request.

### Live rules, triggers and readiness assessment

Read-only GitHub checks returned no repository/inherited rulesets, no open PRs, and no effective rules for `docs/epic-16-ffb75718-records`. The plugin's branch-protection read was refused 403; the existing maintainer CLI's read-only fallback returned 404 `Branch not protected`, consistent with branch metadata `protected: false`. The plugin could not access the workflow-list endpoint; CLI read-only fallback lists `.github/workflows/ci.yml` ID `260846665`, Quality ID `312355133`, other tracked workflows and dynamic Copilot/Dependabot entries as active. Repository hooks list was empty. The installation API returned 401 `A JSON web token could not be decoded`, so installed-app inventory is incomplete. Default Actions token permission is read; PR-review approval is allowed. These observations do not establish app/job hold coverage.

The exact committed CI/Quality push triggers admit main only. Commitlint/CodeQL also restrict push to main; Release is manual and its publisher reusable; Release Evidence push is main/path restricted. Flaky/quarantine governance has write permission but inspected apply paths propose branches/PRs, not a direct main update. No record-ref PR or dispatch is created. None of these reads substitutes for writer/app completeness or a successful pre-push gate.

Base `bc9dbedc6141b750ca92f01b40ac840dc2066704` has successful first push attempts: CI `43880864299` and Quality `43880863888`, both created `2026-11-16T13:57:47Z`; Quality last updated `14:25:29Z`. This corrects no historical red outcome. They belong to the old base, are ineligible for planned T and admit no qualification. No T push run exists or is claimed. Source execution proves no package-mode runtime compatibility.

Readiness rows: planning selection and selected schedule/calendar/appointments accepted; exact T and persistent local ref/worktree prepared; scoped Git authorization received; tested live main unchanged at observation; mandatory pre-push gate failed and remote storage unperformed; writer/app/job coverage incomplete; actual human capacity/retention receipts absent; integration readiness cannot be satisfied by changing the exact candidate under this task. **No-go/terminal operator stop before start.** Any future correction needs a separately authorized owner decision and cannot silently substitute a candidate or revive this slot.

## Tasks & Acceptance — authorized preflight stop record

Implementation handoff for the isolated worktree `/home/administrator/projects/hexalith/.frontcomposer-records/epic-16-ffb75718` only; `{project-root}` in this handoff/context resolves to that worktree. Preserve all preceding content, frozen block and existing frontmatter baseline. Do not execute historical procedures or repeat contacts. No Git commit/push, main edit, dependency initialization, source/workflow change or new test is delegated to the implementation agent; the parent owns already authorized local Git actions and validation evidence.

- [ ] Append the concrete failure/no-go, candidate/ref preparation, actual scoped contact evidence, missing durable storage and bounded jpiquot/CiCd next action above to this worktree's `../../../archive-v6/epic-16-context.md` and `../../../deferred-work.md` (one dated human-owned ledger entry, preserving the existing format). Link this owning section with a relative anchor. Preserve every previous byte.
- [ ] Append dated comments to this worktree's `../../../archive-v6/sprint-status.yaml`, updating only its ordinary `last_updated` value if needed. Keep all YAML semantic states: 16.1/16.2 done, 16.3/Epic 16 in-progress, G-3 open, E11R-AI-1 open and E12R-AI-2 in-progress. State the selected slot does not start, local-only storage and named owner next action; no automatic retry or invented owner decision.
- [ ] Keep this spec in-progress with G-3 open and preserve all historical evidence, Story 16.1/16.2 bytes and the four transferred preflight prefixes. Record actual preparation validation; do not claim remote durability or test runtime behavior. Add no new schema, validator, bundle or workflow.

Given the actual authority, when preparing T/ref and local records, then preserve the user's prior work and restrict new content to the four owning artifact paths on the named record worktree. Given the mandatory checker failure at both original root and exact T, when assessing the authorized future start, then stop qualification and all pushes and report storage as local-only. Given only scoped session statements and unconfirmed human/app/job facts, then claim only their actual coverage. Given no T evidence, then obtain no migration decisions and leave G-3 open. Given this operator stop, then request the actual jpiquot Release Owner/Architect disposition by the existing due rule rather than signing it for them.


## Tasks & Acceptance — authorized preflight stop record completion

These completion entries reconcile the latest three-item implementation handoff without changing its preserved original bytes. They complete local stop-record preparation only; Story 16.3 remains in-progress and G-3 remains open.

- [x] Appended the actual prerequisite failure/no-go, candidate/ref preparation, scoped contact evidence, local-only storage and bounded jpiquot/CiCd next action to `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md` and one human-owned entry in `_bmad-output/initiative-frontcomposer/deferred-work.md`, each linking the owning stop section.
- [x] Appended dated stop comments to `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` and updated only its ordinary `last_updated` value; all story, epic, gate and action-item semantic states remain unchanged.
- [x] Preserved this spec's in-progress/open frontmatter, frozen block, historical evidence, Stories 16.1/16.2 and all four transferred prefixes; recorded actual local artifact/preservation validation below, with no remote durability or runtime-behavior claim.

## File List

Authorized preflight stop-record implementation — 2026-11-16; only these four owning artifact paths change in this handoff.

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`


### Authorized preflight stop-record verification — 2026-11-16

Local implementation checks completed by `2026-11-16T14:50:22Z` in `/home/administrator/projects/hexalith/.frontcomposer-records/epic-16-ffb75718`. The complete spec and its frontmatter context were read before editing. The original handoff checkboxes remain unchanged history; the completion list above reconciles their local preparation result.

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md --base f26304dabf7153c7075fa8c4a82dc8fc537c5ed0` — passed: “Story artifact validation passed.” That existing explicit base includes already committed adoption work; separate current-round assertions bound this handoff to the four owning artifact paths.
- The global artifact-validator form without `--story`/`--base` and `git diff --check` — passed.
- Disposable assertions under `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -` — passed: the four transferred preflight prefixes remain byte-preserved except the ordinary sprint `last_updated` value; the implementation appends only after the pre-implementation spec/context/ledger content. All parsed sprint YAML data is unchanged after excluding `last_updated`, including 16.1/16.2 done, 16.3/Epic 16 in-progress, E11R-AI-1 open/G-3 and E12R-AI-2 in-progress. Story 16.1/16.2 remain byte-identical to the original checkout, and the Story 16.1 SHA-256 remains `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`.
- HEAD is exact T and the selected record branch remains checked out; the original local main ref remains `eddca353d566554af527064925798ec827e07c36`. Index bytes/staged entries (including gitlinks) are unchanged across these checks, and nothing is staged. Working-tree scope is exactly the four pre-existing modified artifact paths, with no untracked files. All four files are CRLF-only with final newlines and no trailing whitespace in new text. All 4 added relative Markdown links (2 unique targets/anchors) resolve.

The first disposable preservation assertion stopped on an older action item without an `id`; the scratch check was corrected to select identified action items and then passed. No repository validator or test was changed. The parent owns final review, full preservation validation and any separately authorized local commit.

This verifies local stop-record preparation only. The parent-supplied missing-config failure remains the push/qualification blocker and was not rerun here. No runtime test, new test, source/workflow/dependency change, remote call, contact, Git mutation, qualification, owner decision, operative migration approval or remote-record durability is claimed. Story 16.3 remains in-progress and G-3 remains open.


### Workspace sync acknowledgment and hold cancellation — 2026-11-16

A further actual acknowledgment arrived from workspace sync lead `01a1e038-b2f9-7831-9b9d-be983eedb85e`, dated **2026-11-16 14:42 UTC** (minute precision supplied). It owns the Agents sync/release task, reports that the original task is complete, never invoked `/pushall`, and has three completed review children with no pending owned sync/write/build/deploy jobs or running AppHosts. Its separate FrontComposer checkout is `11c8377a858a756c4e4069bf08e62db1f58e1733`; its read of live remote main returned the planned base. It does not own the canonical checkout. Its actual commitment covers only its own thread/children: no FrontComposer-main commits/pushes/PR merges, dependency/gitlink/catalog/policy changes or `/pushall` affecting FrontComposer during the selected interval, ending earlier under the stated conditions. It will not push the local eddca353 record commit to main and recognizes that no push may precede a successful mandatory Builds check. It excludes unrelated threads/siblings and supplies no global lock or human acknowledgment. This supersedes only that contact's earlier pending state; the Agents task `01a1e433-7040-7171-8290-a83e9b971e68` has supplied no actual acknowledgment to this execution.

After the observed prerequisite failure and operator stop, terminal notices were sent successfully to all **15** contacted thread IDs by the post-send UTC read **`2026-11-16T14:45:28Z`**. They cancel this attempt's prospective November 17 hold, preserve existing work and sibling autonomy, prohibit an automatic qualification/retry or unauthorized repair/push, and explicitly retain the separate all-path restriction against moving the eddca353 commit or record-ref content onto main. Tool delivery is not a claimed acknowledgment or action by every recipient. Actual cancellation acknowledgments include Projects (child notified), Folders, Conversations (`14:45:42Z`), EventStore 3.19, Parties, CiCd (`14:46 UTC`) and the workspace sync lead (`14:46:08Z`); each remains bounded to its own scope. No future hold is claimed active. The qualification stop is the user's conditional instruction applied to the observed failure, not an inferred human migration decision or Release Owner/Architect disposition. Retention and record-placement restrictions survive hold cancellation.


## Review Triage Log — authorized preflight stop record

All three independent review layers completed on the four-path delta from `bc9dbedc6141b750ca92f01b40ac840dc2066704`. Blind Hunter used 69,782 bytes / 1,000 = 69.782 kB and floor min(floor(sqrt(69.782) + 1), 10) = 9, returning nine findings. Edge Case Hunter returned one transient-state finding; Verification Gap found no gaps. The preserved frontmatter baseline also generated a 2,317,241-byte historical diff containing unrelated already committed work; this review attributes only the selected current preflight/stop-record delta to this execution. No historical source change is attributed to it.

| Finding | Verdict and route | Verified evidence |
| --- | --- | --- |
| AP-BH-1 | low; patch | The preserved plan names the exact candidate but omits a literal source/destination refspec. Local main contains the separate eddca353 record commit. Append the unexecuted exact refspec and explicitly keep this stopped slot non-executable. |
| AP-BH-2 | low; patch | The exact-T failure is independently real, but the stored account paraphrases its disposable command. Append the actual reproducible shell sequence and complete stderr; no new script, bundle or gate is needed. |
| AP-BH-3 | low; patch | Live-rule observations have source descriptions but no bounded observation interval or literal request list. The actual reads all fit the parent's UTC bounds 14:35:53Z–14:41:08Z. Record those bounds and the API/CLI requests without inventing precise individual times. |
| AP-BH-4 | low; patch | The read-only CLI fallback used the already configured `jpiquot` account reported by the initial `gh auth status`. No profile/environment credential change occurred. State that actual boundary explicitly; do not equate the plugin's integration credentials with the CLI. |
| AP-BH-5 | low; patch | Original Folders `01a1e499-eeb0-7623-abd9-c16f714fd0e9` and Tenants `01a1e033-c7ef-77f2-9d9c-8549e82613ba` leads were not individually assessed in this execution. Differently identified later contacts supply no mapping. Name them as unassessed, leaving coverage incomplete. |
| AP-BH-6 | false; rejected | Each receipt is already identified by actual source thread ID, supplied UTC timestamp/precision and scope, and preserved in this execution conversation; those identify retrievable source statements through thread reads/pagination. The active rule requires dated retrievable evidence, not a new coordinate schema or full verbatim transcript. No complete coverage or operative approval is claimed from the summaries. |
| AP-BH-7 | low; patch | Projects/Folders/EventStore 3.19/Parties cancellation messages supplied no authoring time. Add that fact and the parent's post-receipt observation bound 14:49:53Z; do not copy supplied times from other owners or equate tool delivery with acknowledgment. |
| AP-BH-8 | low; patch | The checker mismatch has an explicit owner/action, while other still-missing readiness rows are summarized. Append the accountable routing for writer/human/app/job coverage, capacity and retention; none clears the stopped slot or creates a new due date. |
| AP-BH-9 | low; patch | Numeric old-base run IDs are correct; direct primary-attempt links make their stated scope immediately reviewable. Add those links while retaining old-base ineligibility for T. |
| AP-ECH-1 | low; rejected (carried historical BH-1 / TD-VG-O1) | carried — `in-review` is the workflow's transient review state. The parent restores `in-progress` before final validation/commit; sprint and G-3 remain unchanged. It supplies no qualification or operative acceptance. |

After individual verdicts, the eight surviving items are direct corrections/additions to this operational record: explicit push source, reproduction, observation/authentication provenance, unassessed leads, cancellation precision, residual-owner routing and primary-attempt links. No frozen requirement, source implementation, approval, deadline, workflow or test changes are needed. Re-engage the same implementation agent once for these patches; keep all preserved historical prefixes intact. No unrelated item is deferred.


### Review corrections to the execution and stop record — 2026-11-16

**Exact intended push source (AP-BH-1).** The unexecuted intended candidate push was `git push origin ffb75718c02dafd9b7f0ae777e937d34893962da:refs/heads/main`. This is non-executable for the stopped November 17 slot. It names exact T as the source, never a branch-name push: local `main` carries the distinct `eddca353d566554af527064925798ec827e07c36` record commit, and neither it nor record-ref content may be pushed or integrated onto main under this plan. This clarification preserves the historical handoff and authorizes no push, replacement candidate or resumed attempt.

**Actual exact-T reproduction (AP-BH-2).** The parent's actual disposable reproduction command was the following. It is recorded as completed historical evidence and was not rerun for this correction.

```bash
run-with-temp bash -s <<'SH'
set -euo pipefail
origin_root=/home/administrator/projects/hexalith/frontcomposer
candidate_root="$TMPDIR/candidate"
git clone --quiet --shared --no-checkout "$origin_root" "$candidate_root"
git -C "$candidate_root" remote set-url origin https://github.com/Hexalith/Hexalith.FrontComposer.git
git -C "$candidate_root" checkout --quiet --detach ffb75718c02dafd9b7f0ae777e937d34893962da
git clone --quiet --shared --no-checkout "$origin_root/references/Hexalith.Builds" "$candidate_root/references/Hexalith.Builds"
git -C "$candidate_root/references/Hexalith.Builds" checkout --quiet --detach 65fd22f37b9fad64b595841923cdbe050563ab99
cd "$candidate_root"
PYTHONDONTWRITEBYTECODE=1 python3 references/Hexalith.Builds/check.py
SH
```

Actual exit: **1**. Complete stderr:

```text
/tmp/hexalith-job.MZpxJ5Y3/candidate/.github/hexalith-ci.json: [Errno 2] No such file or directory: '/tmp/hexalith-job.MZpxJ5Y3/candidate/.github/hexalith-ci.json'
```

The private TMPDIR and its contents were removed when `run-with-temp` returned. This evidence preserves the existing missing-config blocker; no repair, dependency initialization or check bypass follows.

**Live-read provenance and authentication boundary (AP-BH-3/4).** The actual readiness/rule observations above fall within the parent's UTC observation bounds **`2026-11-16T14:35:53Z`–`2026-11-16T14:41:08Z`**. These are batch bounds, not individual request timestamps. Literal read requests were:

```text
GET /repos/Hexalith/Hexalith.FrontComposer/branches/main
GET /repos/Hexalith/Hexalith.FrontComposer/rulesets?includes_parents=true
GET /repos/Hexalith/Hexalith.FrontComposer/branches/main/protection
GET /repos/Hexalith/Hexalith.FrontComposer/actions/workflows
GET /repos/Hexalith/Hexalith.FrontComposer/pulls?state=open&per_page=100
GET /repos/Hexalith/Hexalith.FrontComposer/rules/branches/docs%2Fepic-16-ffb75718-records
GET /repos/Hexalith/Hexalith.FrontComposer/installation
GET /repos/Hexalith/Hexalith.FrontComposer/collaborators
GET /repos/Hexalith/Hexalith.FrontComposer/hooks
GET /repos/Hexalith/Hexalith.FrontComposer/actions/permissions
GET /repos/Hexalith/Hexalith.FrontComposer/actions/permissions/workflow
```

The initial `gh auth status` reported the already configured CLI principal `jpiquot`. No `GH_CONFIG_DIR`, `GH_TOKEN`, `GITHUB_TOKEN` or profile modification, or `setup-git`, occurred. The CLI fallback was a read-only capability fallback with no new scope or write retry. Plugin integration credentials and existing CLI credentials are distinct; this record does not equate them. The previously recorded refusals and incomplete app/job inventory remain limitations.

**Unassessed original leads (AP-BH-5).** The original Folders lead `01a1e499-eeb0-7623-abd9-c16f714fd0e9` and Tenants lead `01a1e033-c7ef-77f2-9d9c-8549e82613ba` remain **unassessed in this execution**. Differently identified contacts establish no supersession, exclusion or acknowledgment for either original lead. Writer coverage remains incomplete.

**Cancellation receipt precision (AP-BH-7).** Projects, Folders, EventStore 3.19 and Parties supplied no authoring time for their cancellation acknowledgments. Those acknowledgments had arrived by the parent's UTC read **`2026-11-16T14:49:53Z`**. That is a receipt-observation bound, separate from authoring time and from the earlier successful tool delivery of terminal notices. Supplied cancellation timestamps for Conversations, CiCd and the workspace sync lead remain unchanged; no timestamp is copied to another owner.

**Accountable routing for the remaining readiness rows (AP-BH-8).** These rows remain missing:

| Missing readiness evidence | Accountable next action |
| --- | --- |
| Complete human/editor/other-host/children and `/pushall` scope, inventory and dated owner actions | jpiquot as workspace automation owner works with the actual writer owners to supply their inventory, scope and actual dated actions. |
| Refused `tinouit` contact and incomplete installed-app/scheduled-job inventory | Repository owner jpiquot routes the contact refusal and app/job inventory to the responsible owners; refusal supplies no acknowledgment or broader credential authority. |
| Actual capture/review and three-capacity decision availability | The maintainer, Architect and Release Owner establish actual capture and decision availability; accepted proposed appointments supply no availability receipt. |
| Accepted repository retention responsibility | Repository owner jpiquot explicitly accepts retention of all owning records under the existing same-repository preservation rule. |

These routes do not reopen the stopped slot, authorize repairs or create deadlines beyond the existing bounded disposition due `2026-11-17T10:39:17Z`. jpiquot as Release Owner with Architect involvement still records that actual disposition and accepts or revises the next action in the current decision conversation. No missing receipt, inventory or decision is supplied by this routing text.

**Old-base run links (AP-BH-9).** [CI 43880864299 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/43880864299/attempts/1) and [Quality 43880863888 attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/43880863888/attempts/1) belong only to old base `bc9dbedc6141b750ca92f01b40ac840dc2066704`. Both are ineligible for exact T `ffb75718c02dafd9b7f0ae777e937d34893962da`; neither supplies T qualification, capture or approval.


### Final parent verification and local-record handoff — 2026-11-16

The parent read all eight retained review corrections after the same implementation agent returned, restored the required final `in-progress` state and verified the current tree by `2026-11-16T14:59:18Z`. No review item is deferred. The direct corrections preserve the original preflight/historical bytes and change no operational permission, deadline, evidence admission or approval.

Passed after the corrections: owning artifact validation with `--story _bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md --base f26304dabf7153c7075fa8c4a82dc8fc537c5ed0`; the global artifact validator; `git diff --check`; disposable four-path/prefix/frozen/history/CRLF/YAML/Story 16.1+16.2 preservation assertions; exact T/base-tree equality; unchanged original clean main at `eddca353d566554af527064925798ec827e07c36`; no staged or gitlink changes at those checks; final in-progress/G-3-open state and original baseline/deadlines. Story 16.1 SHA-256 remains `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`. The added relative-link check passed for 8 raw links / 5 unique target-and-anchor pairs; review corrections add only the two known old-base primary-attempt URLs.

The parent's attempted narrower owning-validator command with `--base bc9dbedc6141b750ca92f01b40ac840dc2066704` exited 1 for seven inherited File List entries with no matching story-owned change/accepted classification (five earlier planning files, the M lineage procedure and the November 16 proposal). The documented adoption-base form above passed. No historical File List, validator or source was changed to hide that result; separate assertions prove the current four-path scope.

Only the separately authorized four-file local record commit follows these checks. Its exact full message must pass the pinned commitlint 21.2.4 CLI before use, and installed pre-commit/commit-msg hooks must run. Existing pinned CLI dependencies are reused in the worktree's ignored `node_modules`, without a package install/version change. The local commit's own Git metadata and this execution conversation identify it after creation, avoiding a self-referential commit ID in the committed document. No push follows: the independently reproduced missing `.github/hexalith-ci.json` still blocks every push. The selected record ref/worktree and all original user work are retained locally; new-record remote durability remains missing.

The actual jpiquot Release Owner/Architect disposition remains outstanding, due `2026-11-17T10:39:17Z`; this execution's authorization, operator stop and local commit do not sign it. The owner must accept or revise the concrete CiCd routing and remaining-readiness actions above. No November 17 qualification starts, no T evidence or three migration decisions are fabricated, and G-3/Story 16.3 remain open/in-progress. No release or automatic retry is scheduled.


## Human stop disposition and accepted next action — 2026-11-16

**Actual answer and capacity.** The requesting user answered **“Record the stop and accept this next action”** to the explicit question addressed to jpiquot as Release Owner with Architect involvement. This records Jérôme Piquot's actual bounded owner disposition in that stated capacity, using the already established authority; it does not infer an owner decision from the earlier execution authorization. The first UTC read after the answer arrived was **`2026-11-16T15:02:34Z`**, a receipt observation, not a supplied authoring time. Decision date: 2026-11-16 UTC. Source: this owner decision conversation, Codex thread `01a1e4c9-0aad-7c03-ab11-b6b4dd06c3e8`, replying to the concrete disposition request following local record commit `264411d10d270ee566359cf1f6753d57223b4a9f`.

**Recorded stop.** The selected November 17 `08:00Z`–`16:00Z` qualification slot remains stopped before start for exact T `ffb75718c02dafd9b7f0ae777e937d34893962da`. Its prospective hold was already cancelled. No automatic retry or restart follows. The concrete blocker remains the mandatory `references/Hexalith.Builds/check.py` exit 1 for missing CiCd-owned `.github/hexalith-ci.json` at the exact pinned Builds/candidate tree. All pushes, including the record ref, remain blocked by the successful-check-before-every-push rule.

**Accepted accountable next action.** jpiquot as Release Owner with Architect involvement accepts routing that exact missing-configuration / pinned-Builds mismatch to CiCd ownership for a **separately authorized adoption or compatibility decision**, while preserving local evidence and keeping all pushes blocked. The actual CiCd ownership acknowledgment and bounds are preserved in the [execution record](#authorized-preflight-execution-and-stop--2026-11-16). This accepts that concrete next action; it does not authorize adoption/configuration/workflow edits, a bypass, credential changes, a replacement candidate, a new schedule or execution of the stopped slot. The accepted routing can be communicated to the already identified CiCd owner without asking that session to change the repository.

**Timing and closure boundary.** The actual owner answer was received before the existing disposition due **`2026-11-17T10:39:17Z`**; the pending-human-answer state in earlier sections is superseded from this receipt onward. That due time and every historical deadline remain preserved. The November 17 `07:45Z` preflight cutoff is not extended. The accepted CiCd action remains to be resolved under separate authority. New preflight records and this receipt remain local-only on `refs/heads/docs/epic-16-ffb75718-records`; remote repository durability remains unfulfilled and is reported here. The existing local record commit is preserved, and a subsequent validated local receipt commit may append this answer without modifying main. No local commit is represented as a remote durable record.

The answer supplies no migration approve/reject decision, qualification evidence, final G-3 review, writer availability/hold acknowledgment or general retention acceptance. Complete human/app/job coverage and capacity/retention receipts remain missing; [their accountable routing](#review-corrections-to-the-execution-and-stop-record--2026-11-16) remains unchanged. Stories 16.1/16.2 stay done, Story 16.3 and Epic 16 stay in-progress, G-3/E11R-AI-1 stay open, and E12R-AI-2 stays in-progress. C/R/M history and C's nonoperative statements are untouched; G-8 remains independent. No production release follows.


### Stop receipt routing and verification — 2026-11-16

The accepted routing was sent to the already identified CiCd owner thread `01a1e494-3a92-70f3-8aec-5092e973ca15`; the tool accepted delivery before the parent's next UTC read **`2026-11-16T15:04:32Z`**. The notice quotes the actual owner answer, names the exact mismatch/candidate and local record ref, and explicitly requests no new implementation task, edit, bypass, push or adoption. Delivery is not represented as the recipient's acknowledgment or completion of the separate CiCd decision.

The owning artifact validator with documented adoption base `f26304dabf7153c7075fa8c4a82dc8fc537c5ed0`, the global validator and `git diff --check` passed for this receipt. Disposable `run-with-temp` checks passed for four-path scope, append-only prior/frozen bytes (apart from ordinary sprint `last_updated`), CRLF/final newlines, unchanged YAML semantic data/statuses, unchanged Stories 16.1/16.2 and the new receipt's relative-link target headings. Story 16.1 SHA-256 remains `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`. No runtime behavior changed, so no runtime test or known-failing pre-push check was repeated. The exact receipt-commit message is validated with pinned commitlint before committing, with installed hooks enabled; its resulting local Git metadata identifies that storage commit without a self-reference. Qualification and all pushes remain stopped, and remote durability remains missing.

## Current main and the stopped preflight — 2026-11-22

**Disposition.** Story 16.3 and Epic 16 remain in-progress. G-3 remains open. The signed November 16 stop ended the November 17 slot for `ffb75718c02dafd9b7f0ae777e937d34893962da` before qualification. C's three statements remain nonoperative. The November 21 planning decision retains the existing G-3 terms. [Owner's stop receipt](#human-stop-disposition-and-accepted-next-action--2026-11-16) · [November 21 proposal](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md)

**What reached origin.** A read of the remote heads completed by `2026-11-22T08:50:20Z`. Origin advertised main at `f73a8f25d5e7b6ddd5f2cfd9f76f08ef0b75d290` and returned no head for `docs/epic-16-ffb75718-records`. Both the preflight record `264411d10d270ee566359cf1f6753d57223b4a9f` and the owner's stop receipt `c52a1208f87f686dbbb762a831013b3096b100d9` are reachable through the second parent of merge `66250f89230e1b261b51ce873c83d96176a9d325`. This resolves their earlier local-only status. The merge put the records on main after the slot stopped and before any recorded consumption of T. The record contains no separately authorized preservation disposition accepting main as a replacement for the selected ref. That retention obligation stays open. [Merge and parents](https://github.com/Hexalith/Hexalith.FrontComposer/commit/66250f89230e1b261b51ce873c83d96176a9d325) · [Adopted record-retention rule](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#34-record-lineage-and-retention)

**Which checker rule applies.** T pinned AI.Tools `7ef8166e`, whose guidance required the Builds checker before every push. The recorded exit 1 for the missing `.github/hexalith-ci.json` stands for that preflight. Main now pins AI.Tools `87a738ce`, which requires the checker for modules that have committed the CiCd configuration. The file is absent from the observed main tree, so FrontComposer's existing CI gates apply there. CiCd places FrontComposer after EventStore in its adoption order. Its November 20 workflow-pin proposal treats registration as future work. Neither record contains a CiCd adoption or compatibility decision for the stopped tuple. [Current checker policy](https://github.com/Hexalith/Hexalith.AI.Tools/blob/87a738ceeba8975c0b087bc5ecee7dfbc14bf73c/hexalith-llm-instructions.md#cicd) · [CiCd adoption order](https://github.com/Hexalith/Hexalith.CiCd/blob/b7102103ebbe2d3644f9c080834306d890ccbc3d/docs/ordered-module-adoption.md) · [CiCd workflow-pin proposal](https://github.com/Hexalith/Hexalith.CiCd/blob/b7102103ebbe2d3644f9c080834306d890ccbc3d/docs/proposals/frontcomposer-workflow-pins-20261120/README.md)

**Remaining decision.** The observed main tree pins EventStore `147159db98074b7769645ccc4aaaf0099df03326` and Builds `d532b1e9b1f595e2c9867bfa9780dccd78c9a2d9`. Its pinned catalog defaults to `5.4.0`. These Git inputs establish drift from T. The read-only command `python3 eng/dependency_graph.py validate --commit f73a8f25d5e7b6ddd5f2cfd9f76f08ef0b75d290` exited 1 with `github.com/hexalith/hexalith.platform@0aacf13244fa6b1d9e08d627149d72cf12229167: consumer source projection owner pin changed`. The Architect and Release Owner must decide how to recover this base before selecting it for a future preflight. [Approved recovery requirement](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)

jpiquot, as Release Owner with Architect involvement, owns follow-through with CiCd on the accepted compatibility or adoption route and with the repository owner on retention. A future qualification needs separate candidate and window authorization, writer coverage, available reviewers and approvers, and durable off-main records. G-3 then requires that candidate's timely evidence, separate EventStore-maintainer, FrontComposer-maintainer and Release Owner decisions, and final Release Owner comparison. The owning records contain no such capture, decisions or comparison for this main. [Exact-candidate requirements](../../../prd-frontcomposer/prd-frontcomposer.md#approved-g-3-candidate-identity-and-record-storage--2026-11-16)

**Verification.** The global story-artifact validator and `git diff --check` passed. The owning validator with `--base f26304dabf7153c7075fa8c4a82dc8fc537c5ed0` reported 135 additional paths from the intervening main history. It passed with those exact paths classified using `--unrelated` and `--reason`. They were derived from the adoption-base-to-main diff after removing the adoption-base-to-stop-receipt paths, and verified as inherited from main. Checks also confirmed the four edited records, their historical prefixes, the Story 16.1 and 16.2 file hashes, relative links and unchanged tracker data apart from `last_updated`.

## Dependency restoration on November 22

FrontComposer restored seven direct dependency pins at `a79cc810fafbebcb392a413d24b99ffa70326d58`. The dependency graph validates all 76 edges at that commit and at its documentation-only successor `8199bcf7def7d9ddb39b1704429ba611d59fc08e`. The parent `4cecae4e44a98ccd379c0327f258217c010046da` fails its own check. With that parent as the base and the restoration as the candidate, both push and PR comparisons exit 1 with `consumer source projection owner pin changed` for Platform `0f6468edbb8efd4e47fb272286cb1bfd5baa3255`. Hosted CI failed at “Collect exact graph diff and affected-module proof.” The comparison from the restoration to the documentation successor passes with zero dependency changes and zero affected modules. [Restoration CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/45018052464/attempts/1) · [Verification table](../../../sprint-change-proposal-2026-11-22/sprint-change-proposal-2026-11-22.md#1-what-changed-on-main)

The Architect and Release Owner own the recovery decision. Record the actual event base and candidate, the disposition of the failed restoration, and the affected-module proof required by the approved recovery rule. If the original transition cannot qualify, retain its failure and assess any later candidate on its own evidence. The November 17 slot ended before qualification. A future attempt needs its own authorized window, exact runtime evidence and named owner decisions. Story 16.3 remains in progress and G-3 is open. [Recovery rule](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change) · [G-3 requirements](../../../prd-frontcomposer/prd-frontcomposer.md#approved-g-3-candidate-identity-and-record-storage--2026-11-16)


## Prospective preflight plan — 2026-11-27

**Instruction and scope.** The user selected “(Recommended) Prepare a new prospective preflight plan in `_bmad-output/` for current main (no Git mutations or remote ops)” in conversation `6a58283d-bd0b-4c23-bf1f-9fd54d134c33`. The first post-answer UTC clock observation was `2026-11-27T17:09:34Z`, not a supplied authoring timestamp. This authorizes preparing concrete prospective §3.2 choices under `_bmad-output/` only, with no Git mutations, staging, commits, branches, worktrees, pushes, remote operations, workflow dispatches, session contacts, or fabricated human decisions or acknowledgments.

This section is the concrete prospective handoff under the [approved §§3.1–3.5](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification). **Readiness: no-go.** All choices below are preparation selections; appointments, holds, retention acceptances, and Git operations are unperformed. Nothing schedules a background job or starts qualification. Missing live checks and human receipts remain explicit rather than being signed on any owner's behalf.

### Candidate, tuple disclosure, and push sequence

Local `HEAD`/`main` and local `origin/main` were observed clean at `3dc3867bb48de8792e99f8786a72c0c3946868e4`. This is local remote-tracking evidence, not a fresh live remote read. Already-pushed runs on `3dc3867bb48de8792e99f8786a72c0c3946868e4` cannot satisfy prospective admission.

Choose the following exact **planned, uncreated** commit as T: **`55ed3d84c44b49613d382fa76afcf5bc8d1e3894`**. Its object ID was calculated with `git hash-object -t commit --stdin`, without `-w`; `git cat-file -e` confirms the object does not exist, and no ref or signature was created. Its complete UTF-8 commit payload, with LF lines and a final LF, is:

```text
tree 745f02e19fdb7c26d706c015633890f223be9dcc
parent 3dc3867bb48de8792e99f8786a72c0c3946868e4
author Jérôme Piquot <jpiquot@itaneo.com> 1795799374 +0000
committer Jérôme Piquot <jpiquot@itaneo.com> 1795799374 +0000

chore(16.3): prepare prospective runtime qualification for 5.6.0
```

The author/committer fields use the repository's configured identity and fixed preparation timestamp `2026-11-27T17:09:34Z` (`1795799374 +0000`); they are proposed Git metadata, not a human signature or decision. Pinned `@commitlint/cli@21.2.4` (`./node_modules/.bin/commitlint --verbose`) accepted `chore(16.3): prepare prospective runtime qualification for 5.6.0` with zero problems and zero warnings.

T has the exact tree `745f02e19fdb7c26d706c015633890f223be9dcc` of base `3dc3867bb48de8792e99f8786a72c0c3946868e4`, with no source or dependency change. That tree selects:

- **EventStore source gitlink:** `295b5a6ba584167f21cfef40787477b8814e32da`
- **Builds gitlink:** `bf8a28b4bbcec619e8d9764d335f786f2bafb69e`
- **Platform gitlink:** `3bcac63c6fe20b46687b6e0bb7a333ea8c66fb4d`
- **AI.Tools gitlink:** `44140342fcd7ba9cbdcf7d989ff7c95aa75209d9`
- **Other six committed root-declared gitlinks in tree `745f02e19fdb7c26d706c015633890f223be9dcc`:** `Hexalith.CiCd` `b38c8a7390a9af60251194fe3b9923bf13e88385`, `Hexalith.Commons` `59c22162e6b54a39864dbc5f0ba76056045a411f`, `Hexalith.Memories` `b56f67e57fcb306ca94236f4f906838cc60048eb`, `Hexalith.Parties` `0bd0146f08332b96c7ab550d50ccd5535a809f22`, `Hexalith.PolymorphicSerializations` `a8093f273cd095a3cb86bf59e6042c1843f4d086`, and `Hexalith.Tenants` `5a0441f0b03199d282cee1550443dc68811c1d3b`.
- **EventStore package version and root-preset disclosure:** Root `Directory.Packages.props` (lines 7–14, introduced in `adcc8b3267beb87a9f444a7b18886c9cdd238443` on 2026-11-25) explicitly presets four package-version families that diverge from pinned Builds catalog `bf8a28b4bbcec619e8d9764d335f786f2bafb69e:Props/Directory.Packages.props` before importing it: `HexalithEventStoreVersion` and `HexalithCatalogEventStoreVersion` `5.6.0` vs Builds empty-default `5.5.1` (line 27), `HexalithCommonsVersion` `3.0.4` vs `3.0.2`, `HexalithConversationsVersion` `2.2.0` vs `2.1.0`, and `HexalithPolymorphicSerializationsVersion` `2.0.2` vs `2.0.1` (plus three matching cohort presets: `HexalithMemoriesVersion` `4.1.1`, `HexalithTenantsVersion` `8.0.4`, and `HexalithPartiesVersion` `4.0.1`). `Directory.Build.targets` (lines 72–118) enforces `_FrontComposerRequiredEventStore = 5.6.0` in standalone checkout, reads `_FrontComposerExternalCatalog` only when `!Exists('$(_FrontComposerRepoCatalog)')` (when local `references/Hexalith.Builds/Props/Directory.Packages.props` is absent, allowing `5.4.0`, `5.5.1`, `5.5.2`, or `5.6.0`), forwards `HexalithEventStoreVersion` across project references at evaluation time via `<ItemGroup>` (lines 99–103), and excludes `Hexalith.Builds.Tooling` at target time via `GlobalPropertiesToRemove` inside `SelectFrontComposerTransitiveEventStoreVersion` (lines 109–111). Under [Epic 16 technical decisions](../../../archive-v6/epic-16-context.md#technical-decisions) (catalog-owned package versions; no local override to manufacture a match) and [adopted §3.1](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#31-proposed-approval-identity) (explicit disclosure of root presets/overrides plus full per-project, configuration, target-framework, and source/package-mode evaluation in capture Q), the FrontComposer maintainer, Architect, and Release Owner must decide before execution whether to accept qualifying T with all four disclosed divergent root presets (EventStore `5.6.0`, Commons `3.0.4`, Conversations `2.2.0`, PolymorphicSerializations `2.0.2`) or align `Hexalith.Builds` first. Aligning `Hexalith.Builds` changes the tree, invalidating planned T and requiring a new candidate. Source-mode execution proves no NuGet package-mode runtime compatibility.

**Dependency graph and pre-push checker status.** Local read-only standalone `python3 eng/dependency_graph.py validate --commit 3dc3867bb48de8792e99f8786a72c0c3946868e4` passed (`ok: True`, `76` edges, `errors: None`). However, standalone validation does not supersede prior push-diff governance failures: `python3 eng/dependency_graph.py diff --event push` against immediate parents fails with exit 1 on post-November-22 commits `f3147e72` (`consumer source projection owner pin changed`), `adcc8b32` (`consumer source projection owner pin changed`), and `55445f13` (`consumer Compile/ProjectReference configuration changed from its sealed source projection`), alongside the historical November 22 failed restoration (`4cecae4e` → `a79cc810`, [November 22 proposal](../../../sprint-change-proposal-2026-11-22/sprint-change-proposal-2026-11-22.md#2-approved-edits-and-acceptance)). The Architect and Release Owner disposition covering `4cecae4e` → `a79cc810`, `f3147e72`, `adcc8b32`, and `55445f13` remains unrecorded. `.github/hexalith-ci.json` is absent at `3dc3867bb48de8792e99f8786a72c0c3946868e4`. Under current pinned `Hexalith.AI.Tools` (`44140342fcd7ba9cbdcf7d989ff7c95aa75209d9`), `python3 references/Hexalith.Builds/check.py` is required only after CiCd adoption (when `.github/hexalith-ci.json` is committed), so FrontComposer's existing CI gates apply until adoption. The November 16 missing-config stop remains history for `ffb75718c02dafd9b7f0ae777e937d34893962da`, while the accepted CiCd routing and the repository-owner retention disposition for merge `66250f89230e1b261b51ce873c83d96176a9d325` remain open.

Proposed execution order, executable only after all §3.2 readiness rows and separate operational/Git authority are satisfied:

1. Verify live `origin/main` is still `3dc3867bb48de8792e99f8786a72c0c3946868e4`, confirm the root-preset posture covering all four catalog-divergent presets (EventStore `5.6.0`, Commons `3.0.4`, Conversations `2.2.0`, PolymorphicSerializations `2.0.2`) and all prerequisite source/dependency/governance work are settled, and confirm no seal transition is needed. If prerequisite work changes the tree or live main advances, stop this plan; never silently replace T. G-8 and independent release-blocking work remain separate.
2. Only after explicit separate Git authorization, verify local `main` equals live `origin/main` (`3dc3867bb48de8792e99f8786a72c0c3946868e4`, preventing local-main divergence like November 16 `eddca353`), materialize exact planned T `55ed3d84c44b49613d382fa76afcf5bc8d1e3894`, and verify its full SHA. Create `refs/heads/docs/epic-16-55ed3d84-records` and persistent worktree `/home/administrator/projects/hexalith/.frontcomposer-records/epic-16-55ed3d84` based on T. Because T has the base tree, carry the complete preparation additions in this owning 16.3 spec, Epic 16 context, deferred ledger, and sprint tracking plus actual preflight receipts onto that record ref, preserving all historical content. Inspect live branch absence, repository rules, and workflow triggers; push only the record ref and verify remote reachability by `2026-11-30T07:45:00Z`. Only after verified durable transfer and remote reachability on `refs/heads/docs/epic-16-55ed3d84-records`, dispose of the dirty unstaged `_bmad-output/` modifications in the main checkout under that scoped Git authorization (restoring a clean `main` worktree at `3dc3867bb48de8792e99f8786a72c0c3946868e4`) so `/pushall` or local work cannot commit or push them onto `main`. Keep all records off main.
3. Immediately before `2026-11-30T08:00:00Z`, re-verify live main, writer hold coverage, reviewer/approver availability, and remote record-ref reachability. Perform one ordinary fast-forward push using the exact refspec `git push origin 55ed3d84c44b49613d382fa76afcf5bc8d1e3894:refs/heads/main` (never a bare branch push). Immediately after that push and before admitting any run, verify live `refs/heads/main` equals `55ed3d84c44b49613d382fa76afcf5bc8d1e3894`; stop on mismatch. If a seal transition is required, stop and prepare its exact sequence separately.
4. Admit only the first push-event runs (attempt 1) of exact committed `.github/workflows/ci.yml` and `.github/workflows/quality.yml` at T for `refs/heads/main` and full SHA `55ed3d84c44b49613d382fa76afcf5bc8d1e3894`, created by that future push. Verify committed workflow path identity, push event, main ref, full SHA, and attempt 1. No old-base run, manual dispatch, rerun, failed-run replacement, or C/R/M/November-16 result qualifies. Require successful overall CI and Quality plus every required same-attempt step of committed `.github/workflows/quality.yml` at T (catalog preparation, Gate 2c, and all 18 committed YAML steps and their runtime sub-steps of `epic9-live-acceptance`). Duplicate/ambiguous success or any failure/mismatch ends the attempt.
5. Append capture Q in owning Story 16.1 on `refs/heads/docs/epic-16-55ed3d84-records` (including full per-project, configuration, target-framework, and source/package-mode evaluation of `HexalithEventStoreVersion`), validate, commit, push, and verify remote reachability and immutable link by `min(last required Quality-step success + 2 hours, 2026-11-30T16:00:00Z)`. Obtain three separate actual role decisions (S: EventStore maintainer, FrontComposer maintainer, Release Owner) citing Q, T, and all disclosed limits; store S and Release Owner's final G-3 comparison F on that record ref by `2026-11-30T16:00:00Z`, resolve immutable links after each commit, then recheck live `refs/heads/main` equals T and UTC after F. Prohibit merge, cherry-pick, auto-sync, and any other integration of preflight/Q/S/F records onto main until T consumption, even after the qualification hold ends. Keep all records durably reachable in this same repository through and after consumption until a separately authorized preservation disposition verifies another durable same-repository reference to every record. No publication follows this preparation.

**Terminal handling.** On any failure, rejection, expiry, drift, unmet cutoff, or record-storage failure, preserve all accumulated records, keep G-3 open, and end the hold. Record the concrete terminal blocker and next owner action in the owning 16.3 spec and its context/ledger/sprint records on the authorized record ref when reachable, and obtain the named `jpiquot` Release Owner/Architect disposition by the incident due rule below. If record storage is unavailable, preserve locally available records and any still-reachable committed records, report the storage and durability blocker in the decision channel, and do not claim unreachable storage is durable. No automatic retry, renewed deadline, or candidate substitution follows.

### Selected operating choices — 2026-11-27

| Item | Concrete selection | Actual readiness limitation |
| --- | --- | --- |
| Qualification window | `2026-11-30T08:00:00Z`–`2026-11-30T16:00:00Z` (Monday 09:00–17:00 Europe/Paris, eight hours); complete durable preflight by `2026-11-30T07:45:00Z`. | Proposed slot; no timer, workflow, booking, or confirmed attendance. If readiness is incomplete at `07:45Z`, no attempt starts and this slot lapses without renewal. |
| Capture capacity | Implementation agent prepares records and validation; `jpiquot` as FrontComposer maintainer with Architect involvement reviews capture (09:30Z target; continuous deadline monitoring). | Availability and operational/Git delegation must be established. The two-hour capture deadline overrides the target; if results are late or reviewers unavailable, stop. |
| Role appointments | `jpiquot` separately as EventStore maintainer at 10:30Z, FrontComposer maintainer at 10:45Z, and Release Owner at 11:00Z; final G-3 review target 11:30Z. | Previously confirmed roles are reused, but these are proposed appointments, not accepted bookings or decisions. Absent capacity is no-go. All durable decisions and review remain capped at `16:00Z`. |
| Record ref | `refs/heads/docs/epic-16-55ed3d84-records` in `origin`, repository `Hexalith/Hexalith.FrontComposer`. | Exact chosen new name; live remote absence and repository-rule checks still required. Uncreated and unpushed. Never reuse M's or `ffb75718`'s ref. |
| Persistent isolated worktree | `/home/administrator/projects/hexalith/.frontcomposer-records/epic-16-55ed3d84`, based on T. | Proposed persistent destination outside disposable TMPDIR; creation is unperformed. |
| Requested Git scope | Materialize exact T and the named isolated record ref/worktree; commit only owning 16.1/16.3, Epic 16 context, deferred ledger, and sprint records; ordinary fast-forward pushes limited to `refs/heads/docs/epic-16-55ed3d84-records` and `55ed3d84c44b49613d382fa76afcf5bc8d1e3894:refs/heads/main`. Proposed operator/retention owner: `jpiquot`. | Proposed authorization scope for the repository/Git owner, not a self-issued permission receipt. No force push, merge, branch deletion, dependency/gitlink/workflow/source edit, or publication is included. Current no-Git-mutation scope remains in force. |
| Retention | `jpiquot` as repository owner retains preflight/Q/S/F in this same repository through and after consumption until a separately authorized preservation disposition verifies another durable same-repository reference to every record. | Proposed responsibility; explicit repository-owner acceptance is required, alongside the open retention disposition for November 16 merge `66250f89230e1b261b51ce873c83d96176a9d325`. |
| Decision channel | Current owner conversation `6a58283d-bd0b-4c23-bf1f-9fd54d134c33`, with durable records in this owning 16.3 spec on the chosen record ref. | Identifies the existing active channel; sends no message to any other session. |
| Working calendar | Monday–Friday 09:00–17:00, Europe/Paris (`08:00Z`–`16:00Z` CET), for this future attempt only; incident owner `jpiquot` as Release Owner with Architect involvement. | Proposed prospective calendar, not a claim about historical working hours or personal availability. |
| Incident due rule | For in-window incidents (`observed < 2026-11-30T16:00:00Z`), `due = min(observed + 4 working hours, 2026-11-30T16:00:00Z)` (e.g., incident at `09:00Z` is due `13:00Z`; incident at `14:00Z` is capped at `16:00Z`). For window-expiry or post-cutoff incidents observed at or after `2026-11-30T16:00:00Z` (including a post-F recheck failure at or after `16:00:00Z`), end the hold and attempt immediately with G-3 open and set the post-window terminal disposition due four working hours into the next working day (`2026-12-01T12:00:00Z`), without extending the expired attempt window. | At execution, record actual observation and due times. Supplies no retrospective due time or extension of C/R/M/November-16 deadlines or of the expired November 30 attempt window. |

### Local writer leads and tracked workflow triggers — 2026-11-27

Read-only local observations were collected between `2026-11-27T17:09:34Z` and `2026-11-27T17:09:48Z` using `git worktree list`, `git for-each-ref`, `/proc/*/cwd` + `comm`, `crontab -l`, and tracked `.github/workflows/*.yml` at `3dc3867bb48de8792e99f8786a72c0c3946868e4`. No remote API call, session contact, or hold suspension occurred.

- **Local worktrees, refs, and cron:** Single worktree (`/home/administrator/projects/hexalith/frontcomposer` at `3dc3867b [main]`); only `refs/heads/main`, `refs/remotes/origin/HEAD`, and `refs/remotes/origin/main` exist locally; `crontab -l` reports no crontab for `administrator`.
- **Local process leads and carried-forward unresolved writer leads:** Active local processes with FrontComposer cwd are potential human/editor/agent write surfaces `bash`, `agy`, `lazygit`, `micro`, `codex`, `node-MainThread`/`node_repl.exe`, and `powershell.exe` — leads only, not proof of writes, complete writer coverage, or hold acknowledgments. Observed helper processes `systemd-inhibit`, `pkttyagent`, and `sleep` are excluded as non-writers because they are session-lifecycle/polkit/idle helpers with no repository write surface or Git/editor session of their own. Previously recorded unresolved November 16 writer leads remain carried forward and unaddressed: admin/push collaborator `tinouit` (whose November 16 GitHub issue contact was refused with HTTP 403) and unassessed original session leads Folders `01a1e499-eeb0-7623-abd9-c16f714fd0e9` and Tenants `01a1e033-c7ef-77f2-9d9c-8549e82613ba`. Other hosts, sibling sessions, workspace `/pushall` automation, humans, installed GitHub Apps, and remote scheduled jobs remain outside local observation coverage.
- **Tracked workflow triggers, concurrency, permissions, and external-ref risks at `3dc3867bb48de8792e99f8786a72c0c3946868e4`:**
  - `ci.yml`, `quality.yml`, `commitlint.yml`, and `codeql.yml` restrict `push` triggers to `branches: [main]` and also trigger on `pull_request` (`branches: [main]`); `quality.yml` additionally supports `workflow_dispatch`, and `codeql.yml` additionally runs on `schedule: '27 3 * * 1'`. Both `ci.yml` and `quality.yml` configure `concurrency: cancel-in-progress: true`, so a concurrent run on `main` can cancel an in-flight qualifying run.
  - `dependency-review.yml` triggers on `pull_request` to `main`; `release.yml` is `workflow_dispatch` only; `release-publish.yml` is `workflow_call` only; `release-evidence.yml` triggers on `workflow_run` (`Release` on `main`) or `push` on `main` touching `.github/release-evidence-recovery.json`.
  - `flaky-test-governance.yml` triggers automatically post-CI on `workflow_run` (`CI` on `main`) or `workflow_dispatch` with write permissions (`contents: write`, `issues: write`, `pull-requests: write`, `classify-flake`).
  - `nightly.yml`, `mutation-property-nightly.yml`, `quarantine-governance-nightly.yml`, and `ide-parity-revalidation.yml` use `schedule`/`workflow_dispatch`. In particular, Monday pre-window cron-drift risks exist before `08:00Z` from `quarantine-governance-nightly.yml` (`03:43Z`, `contents: write`, `issues: write`, `pull-requests: write`) and `ide-parity-revalidation.yml` (`06:00Z` Monday, `issues: write`).
  - **Mutable ref and Builds SHA skew:** `quality.yml` invokes mutable `Hexalith/Hexalith.Builds/Github/initialize-build@main`, making `Hexalith.Builds` `main` stability an explicit external-input risk outside T's pinned tree. In addition, `ci.yml` invokes `domain-ci.yml@7d2019adf4591a2c320a9288f76fc5f0f6905f65`, which skews from T's pinned Builds gitlink `bf8a28b4bbcec619e8d9764d335f786f2bafb69e`.
  - An ordinary push to `refs/heads/docs/epic-16-55ed3d84-records` selects none of these push triggers. Live GitHub ruleset/branch-protection/app inspection is still required before execution; never open a PR from the record ref or dispatch a workflow from it.
- **Prospective hold text:** Proposed hold interval `2026-11-30T07:45:00Z`–`2026-11-30T16:00:00Z`, ending earlier at final/terminal disposition, urgent fix, or drift. Execution requires a fresh complete inventory of actual FrontComposer-main writers (sessions, hosts, children, humans, apps, scheduled jobs, synchronization, `/pushall`, plus explicit treatment of `Hexalith.Builds` `main` stability for `quality.yml`'s mutable `initialize-build@main` ref and Monday pre-window cron runs) and dated, retrievable owner acknowledgments naming owner, scope, authorized hold action, and that interval.

### Remaining readiness blockers and accountable routing — 2026-11-27

| Missing readiness evidence | Accountable next action |
| --- | --- |
| Root `Directory.Packages.props` catalog-divergent presets (`HexalithEventStoreVersion`/`HexalithCatalogEventStoreVersion` `5.6.0` vs `5.5.1`, `HexalithCommonsVersion` `3.0.4` vs `3.0.2`, `HexalithConversationsVersion` `2.2.0` vs `2.1.0`, `HexalithPolymorphicSerializationsVersion` `2.0.2` vs `2.0.1`; plus matching cohort presets `Memories` `4.1.1`, `Tenants` `8.0.4`, `Parties` `4.0.1`) | FrontComposer maintainer, Architect, and Release Owner decide whether to qualify T with all four disclosed divergent root presets (plus full capture evaluation) or align `Hexalith.Builds` first (invalidating T). |
| Open dependency-graph push-diff governance disposition for November 22 failed restoration (`4cecae4e` → `a79cc810`) and post-November-22 push-diff failures (`f3147e72`, `adcc8b32`, `55445f13`) | Architect and Release Owner record the disposition and affected-module evidence status covering `4cecae4e` → `a79cc810`, `f3147e72`, `adcc8b32`, and `55445f13` under the [November 22 proposal](../../../sprint-change-proposal-2026-11-22/sprint-change-proposal-2026-11-22.md#2-approved-edits-and-acceptance). |
| Live GitHub `origin/main`, branch-protection/ruleset, workflow, and installed-app checks | Operator with separately authorized read-only remote access inspects live repository state before materializing T or creating the record ref. |
| Complete writer, human, editor, host, app, scheduled-job, `/pushall`, and `Hexalith.Builds` `main` coverage plus dated hold acknowledgments (including carried-forward unresolved `tinouit` HTTP 403 refusal and unassessed November 16 leads `01a1e499-eeb0-7623-abd9-c16f714fd0e9` and `01a1e033-c7ef-77f2-9d9c-8549e82613ba`) | `jpiquot` as workspace automation owner and repository owner coordinates with actual writer owners (and routes `tinouit` and the two unassessed November 16 leads) to supply complete scope inventory and dated acknowledgments before `2026-11-30T07:45:00Z`. |
| Actual capture/review and three-capacity migration-decision availability | `jpiquot` separately confirms availability for EventStore maintainer, FrontComposer maintainer, Release Owner, and Architect capture/decision review. |
| Scoped Git authorization and durable record-ref storage plus retention acceptance | Repository/Git owner `jpiquot` authorizes materializing T, creating/pushing `refs/heads/docs/epic-16-55ed3d84-records`, executing exact T push, accepting retention for the new ref, and recording the retention disposition for November 16 merge `66250f89230e1b261b51ce873c83d96176a9d325` and CiCd follow-through. |

**Readiness result.** Preparation supplies all selectable prospective choices for current main without claiming execution readiness, live remote checks, owner acknowledgments, or migration decisions. C's three statements remain nonoperative; November 17 slot for `ffb75718` stays closed; G-8's production halt remains independent. Story 16.1 and 16.2 remain done (16.2 not invoked); Story 16.3 and Epic 16 remain in-progress; G-3 remains open.

## Tasks & Acceptance — prospective preflight preparation (2026-11-27)

Implementation handoff for this local-only `_bmad-output/` preparation. Preserve all preceding bytes in every updated file, the `<frozen-after-approval>` block, existing `baseline_commit`, `status: 'in-progress'`, `g_3: 'open'`, and byte-identical Stories 16.1 and 16.2. Do not execute Git mutations (no commit, branch, worktree, staging, `git hash-object -w`, or push), remote operations, workflow dispatches, session contacts, or new tests/validators/schemas.

- [x] Append a concise 2026-11-27 prospective preflight summary linking `#prospective-preflight-plan--2026-11-27` to `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md` and one dated entry to `_bmad-output/initiative-frontcomposer/deferred-work.md` (preserving existing format and every prior byte).
- [x] Append dated 2026-11-27 comments to `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` and update only its `last_updated` header/field (preserving all YAML semantic values/statuses: 16.1/16.2 done, 16.3/Epic 16 in-progress, G-3/E11R-AI-1 open, E12R-AI-2 in-progress, and all historical comments).
- [x] Append the `## File List` (listing exactly the four modified files in this round) and `### Prospective preflight verification — 2026-11-27` section to `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`, mark these three tasks `[x]`, and record actual passed local verification results: `python3 eng/validate-story-artifacts.py`, `git diff --check`, commit-payload rehash to `55ed3d84c44b49613d382fa76afcf5bc8d1e3894` + `git cat-file -e` absence check + `./node_modules/.bin/commitlint --verbose`, CRLF-only/final-newline/relative-link checks, exact four-file scope against `3dc3867bb48de8792e99f8786a72c0c3946868e4`, Story 16.1/16.2 SHA-256 preservation, and unchanged sprint YAML semantics apart from `last_updated`.

**Acceptance Criteria — prospective preflight preparation (2026-11-27):**

- Given current local main `3dc3867bb48de8792e99f8786a72c0c3946868e4`, when the prospective preflight plan is prepared, then planned uncreated T `55ed3d84c44b49613d382fa76afcf5bc8d1e3894`, its exact commit payload, EventStore/Builds/root-`5.6.0`-override disclosure, 5-step execution/admission sequence, Monday `2026-11-30` window, record ref/worktree, incident calendar, local workflow/process leads, and open readiness blockers are concretely documented without claiming execution readiness or human receipts.
- Given the local-only preparation scope, when implementation completes, then only the four owning `_bmad-output/implementation-artifacts/` files change relative to `3dc3867bb48de8792e99f8786a72c0c3946868e4`, every prior byte in the three Markdown files and Stories 16.1/16.2 is preserved, sprint YAML semantics change only in `last_updated`, all four files keep CRLF endings and valid relative links, and zero Git or remote mutations occur.
- Given missing live remote checks, root-`5.6.0` posture decision, writer acknowledgments, availability confirmations, and Git authorization, when readiness is assessed, then Story 16.3 and Epic 16 remain `in-progress`, G-3 remains `open`, and no qualification attempt starts.

## File List

Prospective preflight preparation — 2026-11-27; these are the four modified files in this round.

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`

### Prospective preflight verification — 2026-11-27

Local read-only verification completed at `2026-11-27T17:27:13Z` against base `3dc3867bb48de8792e99f8786a72c0c3946868e4` after updating all four owning files, marking the three 2026-11-27 preparation tasks `[x]`, and applying the review-pass corrections:

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py` — passed: “Story artifact validation passed.”
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py --story _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md --base 3dc3867bb48de8792e99f8786a72c0c3946868e4` — exited **1** on **7 inherited historical File List entries** with no matching story-owned change against `3dc3867bb48de8792e99f8786a72c0c3946868e4` (five 2026-11-15 planning artifacts: `sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md`, `prd.md`, `architecture.md`, `epics.md`, `sprint-change-proposal-2026-11-15-epic-16-tuple-freeze.md`; `../legacy-evidence/epic-16-lineage-procedure-2026-11-15.md`; and `sprint-change-proposal-2026-11-16.md`). Historical File Lists were preserved untouched rather than rewritten to mask that result.
- `git diff --check` — passed with zero whitespace errors.
- Commit-payload identity, absence, and commitlint checks:
  - Rehashing the documented exact LF commit payload with `git hash-object -t commit --stdin` (without `-w`) produced `55ed3d84c44b49613d382fa76afcf5bc8d1e3894`.
  - `git cat-file -e 55ed3d84c44b49613d382fa76afcf5bc8d1e3894` exited non-zero, confirming the planned object does not exist.
  - `./node_modules/.bin/commitlint --verbose` (`@commitlint/cli@21.2.4`) accepted `chore(16.3): prepare prospective runtime qualification for 5.6.0` with `0 problems, 0 warnings`.
- Disposable read-only assertions under `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -` — passed:
  - Scope and repository state: exactly the four File List paths under `_bmad-output/implementation-artifacts/` are modified and unstaged relative to `3dc3867bb48de8792e99f8786a72c0c3946868e4`, with zero untracked files; `HEAD`/`main` remains `3dc3867bb48de8792e99f8786a72c0c3946868e4`; nothing is staged; all 10 index gitlink entries equal `HEAD`.
  - Byte and prefix preservation (comparing checked-out bytes via `git cat-file --filters`): every `HEAD` byte of `../../../archive-v6/epic-16-context.md` and `../../../deferred-work.md` is preserved as an exact prefix; every `HEAD` line of this spec is preserved unchanged except line 5 where the parent transiently set `status: 'in-review'` during review (to be restored to `in-progress` by the parent after review); the `<frozen-after-approval>` block and frontmatter `g_3: 'open'` and `baseline_commit: '695d23149c56a6104e81d23a54116b4fb914df95'` are intact.
  - Story 16.1 and 16.2 preservation: both files are byte-identical to `HEAD`, with SHA-256 `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c` (Story 16.1) and `0d2cc04fdf5ffa814cac670b55fcc4011e4b9f71eefc20c36074e65e6c40f78d` (Story 16.2).
  - Sprint tracking semantics: only header line 2 and field line 51 (`last_updated`: `11-22-2026 17:17` → `11-27-2026 17:14`, UTC) changed inside the `HEAD` range, plus appended 2026-11-27 comment lines; parsed YAML is identical to `HEAD` after excluding `last_updated`, with `16-1` done, `16-2` done, `16-3` in-progress, `epic-16` in-progress, `E11R-AI-1` open, and `E12R-AI-2` in-progress.
  - Line endings and links: all four files are CRLF-only (zero bare LF) with trailing CRLF and zero trailing whitespace in added lines; all 7 added relative Markdown links (5 unique target/anchor pairs) and the sprint-status comment anchor (`#prospective-preflight-plan--2026-11-27`) resolve.

This verifies local documentation preparation only. No runtime code, tests, workflows, Git objects/refs, remote state, external coordination, or human migration decisions were created or modified. Story 16.3 and Epic 16 remain `in-progress`, and G-3 remains `open`.


## Review Triage Log — prospective preflight preparation (2026-11-27)

All three independent review layers completed on the four-path delta from `3dc3867bb48de8792e99f8786a72c0c3946868e4` (`38,654` bytes / `38.654` kB; Blind Hunter floor `min(floor(sqrt(38.654) + 1), 10) = 7`). Blind Hunter returned 12 findings, Edge Case Hunter returned 5 findings, and Verification Gap Reviewer reported zero verification gaps plus 1 Other finding. The preserved frontmatter `baseline_commit` (`695d2314...`) spans 693 files of unrelated intervening history on `main`, so this review attributes only the four current preparation paths to this run.

| Finding | Verdict and route | Verified evidence |
| --- | --- | --- |
| PP-VG-O1 | low; rejected (carried historical BH-1 / AP-ECH-1) | carried — `in-review` on line 5 is the workflow's transient Step 4 review state. The parent restores `in-progress` before final verification; sprint tracking and G-3 remain unchanged, and no qualification or operative approval is claimed. |
| PP-BH-1 | low; rejected (carried historical BH-1 / AP-ECH-1) | carried — Same transient Step 4 `in-review` state on line 5 as logged `BH-1` / `AP-ECH-1`; restored to `in-progress` by the parent before final verification. |
| PP-BH-2 | medium; patch | Verified against `.github/workflows/quality.yml` at `3dc3867bb48de8792e99f8786a72c0c3946868e4`: `epic9-live-acceptance` has 18 committed YAML steps (not historical 20/27). Replaced literal 27-step count with requiring every required step of committed `quality.yml` at T (including all 18 committed YAML steps and their runtime sub-steps). |
| PP-BH-3 | medium; patch | Verified against `Directory.Packages.props` lines 7–14 and pinned Builds `bf8a28b4bbcec619e8d9764d335f786f2bafb69e`: three additional root presets diverge (`Commons` `3.0.4`/`3.0.2`, `Conversations` `2.2.0`/`2.1.0`, `PolymorphicSerializations` `2.0.2`/`2.0.1`) alongside EventStore `5.6.0`/`5.5.1`, plus three matching cohort presets (`Memories` `4.1.1`, `Tenants` `8.0.4`, `Parties` `4.0.1`). Disclosed across all four updated files. |
| PP-BH-4 | medium; patch | Verified via `python3 eng/dependency_graph.py diff --event push` against immediate parents: `f3147e72` and `adcc8b32` exit 1 (`consumer source projection owner pin changed`) and `55445f13` exits 1 (`consumer Compile/ProjectReference configuration changed from its sealed source projection`), even though standalone `validate --commit 3dc3867b` passes (76 edges). Replaced supersession wording and routed all four transitions (`4cecae4e` → `a79cc810`, `f3147e72`, `adcc8b32`, `55445f13`) to Architect/Release Owner disposition across all four files. |
| PP-BH-5 | low; patch | Verified against `Directory.Build.targets` lines 72–118: `_FrontComposerExternalCatalog` is read only when `!Exists('$(_FrontComposerRepoCatalog)')`, and `Hexalith.Builds.Tooling` `GlobalPropertiesToRemove` exclusion runs at target time in `SelectFrontComposerTransitiveEventStoreVersion` (lines 109–111) rather than during evaluation-time `<ItemGroup>` forwarding (lines 99–103). Corrected verbatim. |
| PP-BH-6 | medium; patch | Verified against `.github/workflows/*.yml`: added omitted `pull_request` (`branches: [main]`), `quality.yml` `workflow_dispatch`, `codeql.yml` Monday schedule, `ci.yml`/`quality.yml` `concurrency: cancel-in-progress: true`, `flaky-test-governance.yml` post-CI `workflow_run` write permissions (`classify-flake`), and Monday pre-window cron-drift risks (`quarantine-governance-nightly.yml` `03:43Z`, `ide-parity-revalidation.yml` `06:00Z`). |
| PP-BH-7 | medium; patch | Verified against `.github/workflows/quality.yml` and `.github/workflows/ci.yml`: `quality.yml` uses mutable `Hexalith/Hexalith.Builds/Github/initialize-build@main`, and `ci.yml` invokes `domain-ci.yml@7d2019adf4591a2c320a9288f76fc5f0f6905f65` (skewed from T's Builds gitlink `bf8a28b4bbcec619e8d9764d335f786f2bafb69e`). Disclosed both and added `Hexalith.Builds` `main` stability to hold scope/routing. |
| PP-BH-8 | low; patch | Verified via `python3 eng/validate-story-artifacts.py --story ... --base 3dc3867bb48de8792e99f8786a72c0c3946868e4`: exits 1 on 7 inherited historical File List entries (not 6). Documented exact exit-1 result without altering historical File Lists. |
| PP-BH-9 | low; patch | Verified via `git ls-tree HEAD references/`: added the remaining six committed gitlink SHAs (`CiCd`, `Commons`, `Memories`, `Parties`, `PolymorphicSerializations`, `Tenants`) so all 10 gitlinks in tree `745f02e1...` are recorded. |
| PP-BH-10 | low; patch | Added explicit non-writer rationale for local helper processes (`systemd-inhibit`/`pkttyagent`/`sleep`) and carried forward unresolved November 16 writer leads (`tinouit` HTTP 403 refusal, and unassessed session leads `01a1e499-eeb0-7623-abd9-c16f714fd0e9` and `01a1e033-c7ef-77f2-9d9c-8549e82613ba`) into leads and readiness routing. |
| PP-BH-11 | medium; patch | Added local-`main` == live-`origin/main` verification and post-transfer dirty-checkout cleanup guard (only after verified remote durability on `refs/heads/docs/epic-16-55ed3d84-records`) to Step 2. |
| PP-BH-12 | low; patch | Added explicit UTC completion timestamp to `### Prospective preflight verification — 2026-11-27` and stated `UTC` for `last_updated` in the appended `../../../archive-v6/sprint-status.yaml` comment while preserving `MM-DD-YYYY HH:MM` formatting. |
| PP-ECH-1 | medium; patch | Shared root cause with `PP-BH-2`: committed `quality.yml` at T has 18 `epic9-live-acceptance` YAML steps rather than historical 20/27. Patched together with `PP-BH-2`. |
| PP-ECH-2 | medium; patch | Verified against the Incident due rule row: unconditional cap at `2026-11-30T16:00:00Z` yields zero response window for window-expiry or post-F failures observed at/after `16:00:00Z`. Clarified in-window cap vs immediate hold termination and next-working-day `2026-12-01T12:00:00Z` terminal disposition due without extending the expired attempt window. |
| PP-ECH-3 | medium; patch | Shared root cause with `PP-BH-3`: owner posture decision must cover all four divergent root `Directory.Packages.props` presets rather than EventStore alone. Patched together with `PP-BH-3`. |
| PP-ECH-4 | low; rejected (carried historical BH-1 / AP-ECH-1) | carried — Same transient Step 4 `in-review` frontmatter state on line 5; restored to `in-progress` by the parent before final verification. |
| PP-ECH-5 | low; rejected (carried historical BH-1 / AP-ECH-1) | carried — Same transient Step 4 `in-review` frontmatter state on line 5; exact `HEAD` prefix is restored when the parent sets line 5 back to `in-progress`. |

Grouping after individual verdicts: 4 carried transient-status findings rejected (`PP-VG-O1`, `PP-BH-1`, `PP-ECH-4`, `PP-ECH-5`); 14 verified findings grouped into 10 direct patches (`PP-BH-2`/`PP-ECH-1`, `PP-BH-3`/`PP-ECH-3`, `PP-BH-4`, `PP-BH-5`, `PP-BH-6`, `PP-BH-7`, `PP-BH-8`, `PP-BH-9`, `PP-BH-10`, `PP-BH-11`, `PP-BH-12`, `PP-ECH-2`), all applied by re-engaging the original implementation subagent (`6b697644-83dd-46cd-9448-c9824590cdb4`). Zero items deferred; no frozen requirement, runtime code, workflow, Git object/ref, or approval state changed.

### Final parent verification — 2026-11-27

After reviewing every applied patch, restoring frontmatter line 5 from `in-review` back to `in-progress`, and logging all 18 review findings above, parent read-only verification passed on the exact four owning files relative to `3dc3867bb48de8792e99f8786a72c0c3946868e4`:

- `PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/validate-story-artifacts.py` — passed (`Story artifact validation passed.`).
- `git diff --check -- _bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md _bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md _bmad-output/initiative-frontcomposer/deferred-work.md _bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` — passed with zero whitespace errors.
- Exact `HEAD` byte-prefix preservation (via `git cat-file --filters`), CRLF-only endings with trailing CRLF, Story 16.1 SHA-256 `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c` and Story 16.2 SHA-256 `0d2cc04fdf5ffa814cac670b55fcc4011e4b9f71eefc20c36074e65e6c40f78d`, planned commit payload rehash `55ed3d84c44b49613d382fa76afcf5bc8d1e3894` with `git cat-file -e` absence confirmation, `@commitlint/cli@21.2.4` check (`0 problems, 0 warnings`), parsed `sprint-status.yaml` equality apart from `last_updated`, and relative Markdown link/anchor resolution all passed.
- **Unrelated concurrent workspace change preserved:** An external modification to `tests/e2e/helpers/responsive-accessibility.ts` appeared concurrently during this run; this workflow did not touch, stage, or revert it.
- **Concurrent `/pushall` drift observed during final verification (`2026-11-27T17:30:19Z`):** Local `HEAD`/`main` and `origin/main` advanced from `3dc3867bb48de8792e99f8786a72c0c3946868e4` to `31cd7c30acf3146e9cd31b0ae05ca1e164a61dd4` (`build: sync local changes via /pushall`, committer time `2026-11-27T17:21:33Z`, modifying 25 files in `eng/` and `SourceTools`, none of these four owning files). Per Step 1 and adopted §§3.2–3.3, planned uncreated T `55ed3d84c44b49613d382fa76afcf5bc8d1e3894` is therefore **superseded and non-executable before start**; no replacement candidate T is silently substituted. This directly confirms that an active `/pushall` hold must be established before selecting any future candidate.

All four owning `_bmad-output/implementation-artifacts/` files remain unstaged in the working tree. No Git commit, branch, worktree, push, remote operation, workflow dispatch, session contact, or human migration decision occurred. **Story 16.3 and Epic 16 remain `in-progress`; G-3 remains `open`; readiness remains `no-go`.**

## Local graph verification after candidate drift — 2026-11-27

Local `HEAD`, `main` and the cached `origin/main` ref all point to `a3b1e3da2e354cbb03f446541e4988eaab7117c4`. The three commits since the previous plan's base changed SourceTools, test, engineering and backlog files. The committed Git submodule pins, package inputs, workflow files and graph policy match that earlier base. Candidate `55ed3d84c44b49613d382fa76afcf5bc8d1e3894` remains superseded before qualification and its commit object is absent locally. The November 30 slot and proposed record ref are tied to that candidate. Any future attempt requires its own authorized schedule and record storage under [the adopted readiness rules](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification).

**Local verification.** `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/dependency_graph.py validate --commit a3b1e3da2e354cbb03f446541e4988eaab7117c4` passed with 76 edges. For each row below, `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/dependency_graph.py diff --event push --event-base BASE --candidate COMMIT` compared the local committed first parent to its successor.

| Base | Commit | Result |
| --- | --- | --- |
| `4cecae4e44a98ccd379c0327f258217c010046da` | `a79cc810fafbebcb392a413d24b99ffa70326d58` | Exit 1. Platform `0f6468edbb8efd4e47fb272286cb1bfd5baa3255` changed the sealed source projection owner pin. |
| `9d1e4f4939b5991bd754b781fd0130f40c0736e0` | `f3147e728e76feb80fa8980cf6a31ec98d13fc43` | Exit 1. Platform `44dd1e52904cd07ef49be74edd947c75f9b76374` changed the sealed source projection owner pin. |
| `bb01baf481bf570a71e82c34caebd4eabad15a44` | `adcc8b3267beb87a9f444a7b18886c9cdd238443` | Exit 1. Platform `65f18e0eac68435f575742fa64e52c894796b8d4` changed the sealed source projection owner pin. |
| `1be4dc790fdce28a8ad80a8cd984c00610458a52` | `55445f13e1bdaa22a37cd87edbc1684586fa3e71` | Exit 1. Consumer Compile/ProjectReference configuration changed from its sealed source projection. |
| `3dc3867bb48de8792e99f8786a72c0c3946868e4` | `31cd7c30acf3146e9cd31b0ae05ca1e164a61dd4` | Exit 0. Zero dependency changes and zero affected modules. |
| `31cd7c30acf3146e9cd31b0ae05ca1e164a61dd4` | `7d8893e77813429cac37775edbce238d1d41ae4d` | Exit 0. Zero dependency changes and zero affected modules. |
| `7d8893e77813429cac37775edbce238d1d41ae4d` | `a3b1e3da2e354cbb03f446541e4988eaab7117c4` | Exit 0. Zero dependency changes and zero affected modules. |

**Outstanding owner decisions.** The Architect and Release Owner must record a disposition for the four failed comparisons under the [adopted recovery rule](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change). The passing comparisons apply only to the revisions in their rows. The FrontComposer maintainer, Architect and Release Owner must decide whether to align Builds first or authorize qualification with all four root presets disclosed above and evaluate their effective selections in the new capture. Before qualification, the applicable owners must also resolve the CiCd and retention follow-through, confirm live repository state and complete the new attempt's writer coordination, availability, storage and Git authorization.

**Disposition.** Local evidence only. Story 16.3 and Epic 16 remain in progress and G-3 remains open. A future operative migration decision still requires timely exact-candidate evidence, three separate role receipts and the durable Release Owner comparison. No candidate or window is selected in this verification.

## Owner decisions after local graph verification — 2026-11-27

Jérôme Piquot (`jpiquot`) replied in the Story 16.3 owner decision conversation. The first UTC clock read after receipt was `2026-11-27T21:10:56Z`. The four comparisons and package inputs are from commit `55b5db43d2504e7e82508db1d895bf9b9baac62a`. [Confirmed owner roles](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15) · [Verification record](#local-graph-verification-after-candidate-drift--2026-11-27)

### Dependency-graph disposition

`jpiquot`, as Architect and as Release Owner, answered “yes” to adopting the proposed disposition in both roles. Retain the failed results for each of the three Platform pin comparisons (`4cecae4e → a79cc810`, `9d1e4f49 → f3147e72`, `bb01baf4 → adcc8b32`) and the consumer `Compile`/`ProjectReference` comparison (`1be4dc79 → 55445f13`). Keep recovery open until the actual recovery event base and candidate pass comparison and the affected-module evidence is available. [Exact comparisons](#local-graph-verification-after-candidate-drift--2026-11-27) · [Adopted recovery rule](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)

### Package-version direction

`jpiquot` answered “use latest hexalith packages versions.” In response to the follow-up addressed to the Architect, Release Owner, and FrontComposer maintainer, `jpiquot` selected “Align Hexalith.Builds to the latest Hexalith package versions first, then qualify a fresh candidate.” The first UTC clock read after that selection was `2026-11-27T21:11:31Z`. [Package preset disclosure](#prospective-preflight-plan--2026-11-27)

## Builds alignment and graph recovery handoff — 2026-11-27

The [owner decisions above](#owner-decisions-after-local-graph-verification--2026-11-27) settle the package posture and disposition of the four failed comparisons. Keep all four results as recorded. The Architect and Release Owner close dependency recovery only after the actual recovery event base and candidate pass the ordinary comparison and produce the required affected-module evidence. The local push comparison of `55b5db43d2504e7e82508db1d895bf9b9baac62a` to its receipt-only successor `ddb2e8a667f1fd7afa4bc3217a6d23307b055c70` passed with zero dependency changes and zero affected modules. That result covers the receipt commit only. [Exact failed comparisons](#local-graph-verification-after-candidate-drift--2026-11-27) · [Recovery rule](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)

**Package alignment lead.** FrontComposer still selects Builds `bf8a28b4bbcec619e8d9764d335f786f2bafb69e`. The local Builds `refs/remotes/origin/main` and `v6.9.0` tag resolve to `87d45477c16fef2b3db706d2531e1cf3ff98640f`. The table compares the committed root presets with the catalog defaults at those revisions. The newer local catalog matches the four previously divergent families and moves the Memories and Tenants defaults ahead of the root presets. This is a local lead. The alignment owners still need to confirm the eligible Builds revision, published package availability and effective selections.

| Package family | FrontComposer root preset | Pinned Builds default | Local `v6.9.0` Builds default |
| --- | --- | --- | --- |
| EventStore | `5.6.0` | `5.5.1` | `5.6.0` |
| Commons | `3.0.4` | `3.0.2` | `3.0.4` |
| Conversations | `2.2.0` | `2.1.0` | `2.2.0` |
| PolymorphicSerializations | `2.0.2` | `2.0.1` | `2.0.2` |
| Memories | `4.1.1` | `4.1.1` | `4.1.2` |
| Tenants | `8.0.4` | `8.0.4` | `8.1.0` |
| Parties | `4.0.1` | `4.0.1` | `4.0.1` |

**Ownership and sequencing.** The FrontComposer maintainer and Architect take the package alignment to Hexalith.Builds for catalog support and Hexalith.CiCd for the owned Builds gitlink and any affected workflow references. Review the full catalog delta and affected dependency graph, including the root presets that can mask updated defaults. The current Platform consumer source projection seals both the root Builds revision and the root MSBuild configuration. Use the adopted directional transition, with its policy-only preparation, exact selector move and policy retirement, for any change to that sealed projection. The Architect and Release Owner verify the real recovery event coordinates and affected-module evidence before a fresh candidate enters preflight. [Ownership contract](../../../../../references/Hexalith.CiCd/templates/partials/ownership-block.txt.j2) · [Current graph policy](../../../../../eng/dependency-graph-policy.json) · [Adopted transition](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)

**Qualification.** After alignment and recovery, the Release Owner with Architect completes candidate-specific readiness under adopted §3.2. It requires the exact candidate and live main check, an authorized window, coordinated writer hold, reviewer and approver availability, and authorized durable off-main record storage. The accepted CiCd follow-through and the retention disposition for merge `66250f89230e1b261b51ce873c83d96176a9d325` remain open. G-3 still requires timely exact-candidate Story 16.1 evidence, three separate migration decisions and the durable final Release Owner comparison. Story 16.3 and Epic 16 remain in progress and G-3 stays open. [Readiness rules](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification) · [Record retention](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#34-record-lineage-and-retention)

## Builds catalog verification and owner coordination — 2026-11-27

Live FrontComposer `main` resolves to the handoff commit `7b6515ea887749afd0975a6b3435cb42d44ff7d8`. Its committed graph validates with 76 edges. The latest stable Builds release is `v6.9.1` at `91cb7cba990ffdf82930f9bf8cb68aef41baba76`. CiCd selected that release in `7660e0a8e1578b486be3cbab7a13c4dd08d46f23` and its delivery run passed. Builds `main` at `028d886371c830b77bffd9bac379051492187a25` contains the subsequent Parties catalog and audit updates. It also contains unreleased tooling changes. The current released and centrally selected catalog still uses Parties `4.0.1`. [Builds release](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.9.1) · [CiCd delivery](https://github.com/Hexalith/Hexalith.CiCd/actions/runs/46015398925) · [Builds comparison](https://github.com/Hexalith/Hexalith.Builds/compare/v6.9.1...028d886371c830b77bffd9bac379051492187a25)

| Package family | Pinned Builds default | Effective FrontComposer Release | `v6.9.1` default | Latest published family |
| --- | --- | --- | --- | --- |
| EventStore | `5.5.1` | `5.6.0` | `5.6.0` | `5.6.0` |
| Commons | `3.0.2` | `3.0.4` | `3.0.4` | `3.0.4` |
| Conversations | `2.1.0` | `2.2.0` | `2.2.0` | `2.2.0` |
| PolymorphicSerializations | `2.0.1` | `2.0.2` | `2.0.2` | `2.0.2` |
| Memories | `4.1.1` | `4.1.1` | `4.1.4` | `4.1.4` |
| Tenants | `8.0.4` | `8.0.4` | `8.1.1` | `8.1.1` |
| Parties and Parties.Aspire | `4.0.1` | `4.0.1` | `4.0.1` | `4.0.2` |

AppHost Release MSBuild evaluation confirmed `UseNuGetDeps=true`, with Memories and Tenants source flags false. Both EventStore properties select `5.6.0`. Using the released catalog with the current root presets would still select Memories `4.1.1` and Tenants `8.0.4`. The local latest-package rehearsal selects Memories `4.1.4`, Tenants `8.1.1` and both Parties properties at `4.0.2`. These are MSBuild property and package-row observations. The Release AppHost's evaluated direct Hexalith package reference is `Hexalith.EventStore.Aspire`.

NuGet.org's V3 feed confirmed the latest stable versions above for all 50 cataloged package IDs in the seven families. The separate `Hexalith.Tenants.UI` and `Hexalith.Parties.UI` IDs returned HTTP 404. Both are opt-in references in FrontComposer UI and its default Release evaluation leaves the opt-in disabled. [Memories Contracts](https://www.nuget.org/packages/Hexalith.Memories.Contracts/4.1.4) · [Tenants Contracts](https://www.nuget.org/packages/Hexalith.Tenants.Contracts/8.1.1) · [Parties Contracts](https://www.nuget.org/packages/Hexalith.Parties.Contracts/4.0.2) · [Parties Aspire](https://www.nuget.org/packages/Hexalith.Parties.Aspire/4.0.2)

The catalog diff also advances FrontComposer `6.1.0 → 6.2.0`, Folders `2.0.1 → 2.2.1`, Works.Contracts `1.0.2 → 2.0.0`, Radzen.Blazor `13.2.1 → 13.3.0`, and Verify and Verify.XunitV3 `33.7.2 → 33.7.3`. It adds central rows for Conversations and Folders EventStoreExtensions and release declarations for EventStore, Memories and Tenants. The Verify changes require exact successor semantic expectations because the current FrontComposer profile requires `33.7.2`.

Owner requests are open. Builds owns publication of the catalog successor with both Parties `4.0.2` defaults. CiCd owns the pin delivery and will identify the affected workflow references and actual FrontComposer event coordinates. FrontComposer's maintainer and Architect review the target presets and exact transition policy before that delivery. [Builds #213](https://github.com/Hexalith/Hexalith.Builds/issues/213) · [CiCd #10](https://github.com/Hexalith/Hexalith.CiCd/issues/10)

### Directional transition rehearsal and recovery status

The proposed checker support selects an endpoint from the exact committed owner revision, direct selector digest and consumer MSBuild configuration digest. It permits the Platform revision to stay fixed while the root Builds selector and presets change. Policy-only staging and retirement, refusal of self-authorization and reverse movement, and validation of the complete selected endpoint still apply. The initial local moves refused both catalog revisions under the old Verify expectations. The successful rehearsal staged successor expectations of `33.7.3` for Verify and Verify.XunitV3 before moving the selector. [Graph checker](../../../../../eng/dependency_graph.py) · [Regression tests](../../../../../tests/eng/test_dependency_graph.py)

The following comparisons used disposable local commits derived from the live handoff and Builds development commit `028d886371c830b77bffd9bac379051492187a25`. Those commits are rehearsal coordinates. The production policy and owned gitlink await the owner-reviewed release and delivery.

| Stage | Event base | Candidate | Result |
| --- | --- | --- | --- |
| Deploy checker support at the original selection | `7b6515ea887749afd0975a6b3435cb42d44ff7d8` | `be6fca01292651cee55f39432b2732469953454d` | Push pass, zero changes and zero affected modules |
| Stage target projection in a policy-only commit | `be6fca01292651cee55f39432b2732469953454d` | `25b38b33d40041056228d8280e3dbfffcbbe52c4` | Push pass, zero changes and zero affected modules |
| Move the Builds selector and the three root presets | `25b38b33d40041056228d8280e3dbfffcbbe52c4` | `69a9a817d7811d2c70ceac6fc5e7c5acc8e389fb` | PR and push pass, two changes and one affected module |
| Retire the consumed authorization in a policy-only commit | `69a9a817d7811d2c70ceac6fc5e7c5acc8e389fb` | `fdb2f79f05c960db54e2aabf6a379ab1de12f840` | Push pass, zero changes and zero affected modules. The retired policy validates 76 edges. |

The move changed FrontComposer's root Builds gitlink and Builds' nested AI.Tools gitlink. The graph subsumed the nested change under the Builds build, selected Builds at `028d886371c830b77bffd9bac379051492187a25`, and passed its exact policy-defined Release NuGet restore and build, both with exit 0. The push comparison digest is `a93e1214b3f66b1a333cdbff36037cd209c06b772d7f996f5183c7f01e8a65d2`. The affected build result digest is `edae81b502051e366f1ad123d6159398cf95c829f8fdc766093bbfecff75a50d`. [Local comparison](../../../../../artifacts/story-16-3-builds-alignment-2026-11-27/reviewed-preview-04-move-push.json) · [Local affected build](../../../../../artifacts/story-16-3-builds-alignment-2026-11-27/reviewed-preview-08-affected-results.json)

All four historical comparisons reproduced their recorded exit 1 results. Once the successor is published and selected, derive the complete target from the actual committed selectors and configuration, review it with the Architect and Release Owner, stage it separately, and capture the normal hosted comparison and affected-module results for the exact delivery event base and candidate. Recovery remains open pending that evidence and owner acceptance. **Story 16.3 and Epic 16 remain in progress. G-3 remains open pending fresh Story 16.1 qualification, separate EventStore-maintainer, FrontComposer-maintainer and Release Owner migration decisions, and the durable final Release Owner comparison.**

## Builds publication blocker and checker support review — 2026-11-27

FrontComposer main advanced from `7b6515ea887749afd0975a6b3435cb42d44ff7d8` to `72a068715f7ed331d8a43b9ec52142e033a5f5b2` with the rehearsed checker support and regression. The root Builds pin remains `bf8a28b4bbcec619e8d9764d335f786f2bafb69e`. The root presets, workflow files and graph policy match the handoff tree. Local validation found 76 edges. The exact local push comparison passed with zero dependency changes, zero affected modules and evidence digest `1ca386a26ea0a6315fdfb52a28ebf7542c0db7b5ea5239984bbe68626e4ef854`. The dependency-graph suite ran 201 tests with 2 skips. All four historical comparisons reproduced exit 1 with the previously recorded reasons. Architect and Release Owner review of the checker support was requested in CiCd #10. [Support commit](https://github.com/Hexalith/Hexalith.FrontComposer/commit/72a068715f7ed331d8a43b9ec52142e033a5f5b2) · [Support push CI, run 46078284319, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46078284319/attempts/1) · [Review request](https://github.com/Hexalith/Hexalith.CiCd/issues/10#issuecomment-7229592879)

The latest stable Builds release is still `v6.9.1` at tag commit `91cb7cba990ffdf82930f9bf8cb68aef41baba76`. CiCd main `dee6d59a1b20ec046a6a07093f6050907fa417f8` still selects that tag through `builds-version`, last changed at `7660e0a8e1578b486be3cbab7a13c4dd08d46f23`. Both Parties defaults in the stable release are 4.0.1. Builds main `a0c8b64ec1a9492220a4caa5487574296263f8e1` contains both 4.0.2 defaults and the audit and declaration updates. Its changes since the rehearsal's Builds commit `028d886371c830b77bffd9bac379051492187a25` leave those catalog files identical. Builds #213 has been asked for the first stable tag and exact commit that ship this catalog. CiCd selection of that successor and the FrontComposer delivery plan, including workflow refs, are pending. [Stable release](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.9.1) · [CiCd selector](https://github.com/Hexalith/Hexalith.CiCd/blob/dee6d59a1b20ec046a6a07093f6050907fa417f8/builds-version) · [Builds #213 confirmation request](https://github.com/Hexalith/Hexalith.Builds/issues/213#issuecomment-7229589846)

The complete pinned-to-preview catalog diff advances Commons 3.0.2 → 3.0.4, Conversations 2.1.0 → 2.2.0, EventStore 5.5.1 → 5.6.0, Folders 2.0.1 → 2.2.1, FrontComposer 6.1.0 → 6.2.0, Memories 4.1.1 → 4.1.4, Parties and Parties.Aspire 4.0.1 → 4.0.2, PolymorphicSerializations 2.0.1 → 2.0.2, and Tenants 8.0.4 → 8.1.1. Central rows advance Works.Contracts 1.0.2 → 2.0.0, Radzen.Blazor 13.2.1 → 13.3.0, and Verify and Verify.XunitV3 33.7.2 → 33.7.3. They add Conversations and Folders EventStoreExtensions. The release declarations add EventStore 5.5.2 and 5.6.0, Memories 4.1.2 and 4.1.4, Parties 4.0.2, and Tenants 8.1.0 and 8.1.1. The package-version audit also changes. [Pinned-to-preview Builds comparison](https://github.com/Hexalith/Hexalith.Builds/compare/bf8a28b4bbcec619e8d9764d335f786f2bafb69e...a0c8b64ec1a9492220a4caa5487574296263f8e1)

| Effective MSBuild Release selection | Live FrontComposer | Stable v6.9.1 with live presets | Unreleased Builds preview with proposed presets |
| --- | --- | --- | --- |
| Memories | 4.1.1 | 4.1.1 | 4.1.4 |
| Tenants | 8.0.4 | 8.0.4 | 8.1.1 |
| Parties | 4.0.1 | 4.0.1 | 4.0.2 |
| Parties.Aspire | 4.0.1 | 4.0.1 | 4.0.2 |
| Verify and Verify.XunitV3 | 33.7.2 | 33.7.3 | 33.7.3 |

The exact committed AppHost and SourceTools test project were evaluated in Release. All three configurations use NuGet dependencies in AppHost, with project references and the Memories and Tenants source flags disabled. The four aligned root families evaluate to the same values in all three configurations. The NuGet.org feed lists all six preview package versions checked in the table. Keep both active Verify expectations at 33.7.2 for the source endpoint. The reviewed successor profile needs 33.7.3 for both packages.

Publication blocks derivation of the complete target projection for Architect and Release Owner review. After their target review, stage the transition in a policy-only change. The subsequent selector move needs the CiCd-owned Builds pin, the coordinated workflow refs confirmed by CiCd and the three FrontComposer presets. Record the normal hosted recovery push with the full event base and candidate, CI run and attempt, graph evidence digest, and the affected-module restore and build results. Obtain Architect and Release Owner acceptance for that exact pair. Retire the transition in a separate policy-only change after the move passes.

Story 16.3 and Epic 16 remain in progress. G-3 remains open pending fresh Story 16.1 candidate qualification, separate migration decisions from the EventStore maintainer, FrontComposer maintainer and Release Owner, and the durable final Release Owner comparison.

## Checker support CI outcome and Builds delivery blocker — 2026-11-27

Live FrontComposer main was the story-only successor `59d0210abada63ae3ba898954d4ba934bed1c906`. It retains the checker and regression from `72a068715f7ed331d8a43b9ec52142e033a5f5b2`, the root Builds gitlink at `bf8a28b4bbcec619e8d9764d335f786f2bafb69e`, and the original root presets, workflows and graph policy. [Live main observation](https://github.com/Hexalith/Hexalith.FrontComposer/commit/59d0210abada63ae3ba898954d4ba934bed1c906)

The support commit's normal push CI, run `46078284319` attempt `1`, was canceled by a higher-priority request in the `ci-refs/heads/main` concurrency group. Restore and build succeeded. Tier 1 Microsoft.Testing.Platform was interrupted, and dependency-governance ran no steps and produced no hosted graph comparison. The separate push run `46078912682`, attempt `1`, on the story-only successor was still in progress at the check. [Support CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46078284319/attempts/1) · [Build job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46078284319/job/140771062584) · [Successor CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46078912682/attempts/1)

Local committed-object validation passed on `59d0210abada63ae3ba898954d4ba934bed1c906` with 76 edges. The support push comparison reproduced digest `1ca386a26ea0a6315fdfb52a28ebf7542c0db7b5ea5239984bbe68626e4ef854`. The local comparison from the support commit to the story-only successor passed with digest `2aa05a83f9f231b205a8b35ed59dc8e83bee38df6739a8cb83aeb0ca1e5b61ae`. Both local comparisons returned zero changes and zero affected modules. The dependency-graph suite passed, with 201 tests run and 2 skipped. All four [historical comparisons](#local-graph-verification-after-candidate-drift--2026-11-27) reproduced exit 1 with their recorded reasons. The new evidence was posted in CiCd #10 with a request for separate checker-support dispositions from the Architect and Release Owner. Both dispositions are pending. [Checker support review follow-up](https://github.com/Hexalith/Hexalith.CiCd/issues/10#issuecomment-7229715883)

The latest published stable Builds tag is `v6.9.1` at `91cb7cba990ffdf82930f9bf8cb68aef41baba76`. Its two Parties defaults are `4.0.1`. Builds main `bb38c3e42f48f37de76c77983e4de83d99f619b7` carries both `4.0.2` defaults and the Parties declaration and audit. The first published stable tag and full commit with those defaults are still pending in Builds #213. CiCd main `dee6d59a1b20ec046a6a07093f6050907fa417f8` still selects `v6.9.1`. The successor selection, delivery path and affected workflow refs remain unconfirmed in CiCd #10. The earlier workflow pin proposal was based on `v6.4.4`. [Stable release](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.9.1) · [Builds publication follow-up](https://github.com/Hexalith/Hexalith.Builds/issues/213#issuecomment-7229711850) · [CiCd selector](https://github.com/Hexalith/Hexalith.CiCd/blob/dee6d59a1b20ec046a6a07093f6050907fa417f8/builds-version) · [CiCd delivery follow-up](https://github.com/Hexalith/Hexalith.CiCd/issues/10#issuecomment-7229715883)

The complete pinned-to-preview catalog and declaration diff matches the preceding inventory with the Radzen.Blazor target now `13.4.0` from `13.2.1`. The only selection changes from the published `v6.9.1` catalog to this preview are both Parties defaults `4.0.1 → 4.0.2` and Radzen.Blazor `13.3.0 → 13.4.0`. That comparison adds the Parties `4.0.2` declaration and refreshes audit records for eight Parties IDs and Radzen.Blazor. [Full pinned-to-preview diff](https://github.com/Hexalith/Hexalith.Builds/compare/bf8a28b4bbcec619e8d9764d335f786f2bafb69e...bb38c3e42f48f37de76c77983e4de83d99f619b7) · [Stable-to-preview diff](https://github.com/Hexalith/Hexalith.Builds/compare/v6.9.1...bb38c3e42f48f37de76c77983e4de83d99f619b7)

MSBuild Release evaluation used the committed AppHost and SourceTools test project. Live and stable-with-live-presets match the preceding selection table. The unreleased preview with the three proposed root presets selects Memories `4.1.4`, Tenants `8.1.1`, Parties and Parties.Aspire `4.0.2`, and Verify and Verify.XunitV3 `33.7.3`. The AppHost uses NuGet dependencies with project references and the Memories and Tenants source flags disabled. NuGet.org lists all six queried versions. The future successor profile needs `33.7.3` for both Verify packages. The active profile continues to require `33.7.2`.

Publication and CiCd delivery confirmation block an exact target review. The policy-only staging, coordinated selector move, hosted recovery evidence and exact-pair acceptance, and separate policy-only retirement remain pending. Story 16.3 and Epic 16 remain in progress. G-3 remains open pending fresh Story 16.1 candidate qualification, separate migration decisions from the EventStore maintainer, FrontComposer maintainer and Release Owner, and the durable final Release Owner comparison.

## Builds v6.9.2 release and exact projection review — 2026-11-28

The publication prerequisite is met. Builds published stable `v6.9.2` at `2026-11-27T23:26:59Z`. The tag resolves directly to `bb38c3e42f48f37de76c77983e4de83d99f619b7`, the first published stable catalog with both Parties defaults at `4.0.2` and the associated release declaration and audit. It is the same committed catalog used in the preceding full-delta recheck, including Radzen.Blazor `13.4.0`. [Stable release](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.9.2) · [Publication verification in Builds #213](https://github.com/Hexalith/Hexalith.Builds/issues/213#issuecomment-7230427972) · [Full pinned-to-release catalog comparison](https://github.com/Hexalith/Hexalith.Builds/compare/bf8a28b4bbcec619e8d9764d335f786f2bafb69e...v6.9.2)

Live FrontComposer main still resolves to `59d0210abada63ae3ba898954d4ba934bed1c906` with the original selection. Its normal push CI run `46078912682`, attempt `1`, passed dependency governance. The downloaded hosted graph artifact records `72a068715f7ed331d8a43b9ec52142e033a5f5b2` → `59d0210abada63ae3ba898954d4ba934bed1c906`, zero changes, zero affected modules, and digest `2aa05a83f9f231b205a8b35ed59dc8e83bee38df6739a8cb83aeb0ca1e5b61ae`. This is checker evidence at the original selection. The canceled support run and the four historical failed comparisons remain recorded. [Successor CI attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46078912682/attempts/1) · [Hosted graph artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46078912682/artifacts/15237255060)

The complete policy transition was derived from committed Git trees, including the Platform inventory and both source file hashes, compile links, all direct selectors, the consumer MSBuild configuration and the successor semantic profile. Its canonical digest is `9026032516a8a7f7094ad51837555af896967f98ea0f172ecc9dbb70fe0a83ad`. The target keeps Platform `3bcac63c6fe20b46687b6e0bb7a333ea8c66fb4d` and its inventory and source links. The successor Builds gitlink is `bb38c3e42f48f37de76c77983e4de83d99f619b7`, the target direct-selector hash is `0a1f19d5be942fb920f8da2c1f49eae5bc767183353d766d153133aae5265f4c`, and the target consumer configuration hash is `60258dfc12c24beafc497c672847fa9ae24d6b5f6c4e7bc66edc5aed2ede87f6`. Both Verify expectations become `33.7.3` only at the target. The current profile requires `33.7.2`. The complete transition and request for separate Architect and Release Owner reviews are recorded in CiCd #10. [Review request and complete transition](https://github.com/Hexalith/Hexalith.CiCd/issues/10#issuecomment-7230442507) · [Local derivation and proposed policy](../../../../../artifacts/story-16-3-builds-alignment-2026-11-27/released-v6.9.2/projection-review.json)

Release MSBuild evaluation with the published catalog and the three proposed presets confirmed Memories `4.1.4`, Tenants `8.1.1`, Parties and Parties.Aspire `4.0.2`, and Verify and Verify.XunitV3 `33.7.3`. AppHost evaluated in NuGet mode with project references and both source flags disabled. [Release evaluation](../../../../../artifacts/story-16-3-builds-alignment-2026-11-27/released-v6.9.2/release-msbuild.json)

Disposable committed trees passed the policy-only staging and retirement push comparisons with zero changes and zero affected modules. The selector move passed both PR and push comparisons with two graph changes and one affected module. The local push comparison from `b5d10dfabbf0301273864758070746f8ee9fc189` to `57fe1b1a4830ae2580335ae72e4d5b3952d9e517` produced digest `92137eb0dc080f853a7b65a678afe4eabea01b941013610f4ea0705e7db5d953`. The policy-authorized Release NuGet restore and build of Builds at `bb38c3e42f48f37de76c77983e4de83d99f619b7` both exited 0, with result digest `8579a4e075d180f408bb31d36fb0344b44082849723c4238ac0ec976896e9ba4`. The retired policy validated 76 edges. The rehearsal used the existing workflow refs. [Local move comparison](../../../../../artifacts/story-16-3-builds-alignment-2026-11-27/released-v6.9.2/move-push.json) · [Local affected results](../../../../../artifacts/story-16-3-builds-alignment-2026-11-27/released-v6.9.2/local-affected-results.json)

CiCd main `dee6d59a1b20ec046a6a07093f6050907fa417f8` still selects `v6.9.1`. The exact `v6.9.2` selection, the delivery path pairing the owned Builds gitlink with the three presets, the workflow ref disposition, and both projection reviews are pending. Policy staging, the actual selector move, its normal hosted comparison and exact-pair acceptance, and separate policy retirement remain pending. Story 16.3 and Epic 16 remain in progress. G-3 remains open pending fresh Story 16.1 candidate qualification, separate migration decisions from the EventStore maintainer, FrontComposer maintainer and Release Owner, and the durable final Release Owner comparison. [CiCd selector](https://github.com/Hexalith/Hexalith.CiCd/blob/dee6d59a1b20ec046a6a07093f6050907fa417f8/builds-version) · [Delivery confirmation request](https://github.com/Hexalith/Hexalith.CiCd/issues/10#issuecomment-7230442507)

## Main readiness after the Builds release record — 2026-11-28

At the `2026-11-28T00:37:21Z` GitHub observation, FrontComposer main was the documentation successor `1997137d0de7dec2a0a6f592a4ae9ab85b11949b`. Its committed diff from `59d0210abada63ae3ba898954d4ba934bed1c906` changes only this spec. The Builds pin is still `bf8a28b4bbcec619e8d9764d335f786f2bafb69e`. Push CI `46085047579`, attempt `1`, passed including dependency governance. The hosted artifact records that exact pair, zero changes and zero affected modules, and matches the local comparison digest `a7e265ea33682b3bafeec8f444c042572fd0fc2ff7352a861c492a3abfa611b5`. Local validation passed with 76 edges. These results cover the original selection. [Main commit](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1997137d0de7dec2a0a6f592a4ae9ab85b11949b) · [Push CI attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46085047579/attempts/1) · [Hosted graph artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46085047579/artifacts/15239190895)

Push Quality `46085047315`, attempt `1`, failed on the same commit. The graph tests completed in the Gate 2b step. The step then failed when `FiniteTriageTests.setUpClass` raised `finite_triage.AdmissionError` with `Changed current production source: src/Hexalith.FrontComposer.SourceTools/Parsing/AttributeParser.cs`. The job also reports failures in Quarantine Summary and Coverage Summary. Locally, `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_mutation_triage.py` reproduced the admission error (exit 1, nine tests run, one setup error). The FrontComposer maintainer and Architect own the mutation admission failure as a prerequisite for a future qualification. [Quality attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46085047315/attempts/1) · [Build-and-test job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46085047315/job/140792547632)

Builds `v6.9.2` is published. At the check, CiCd main `dee6d59a1b20ec046a6a07093f6050907fa417f8` still selected `v6.9.1`, and CiCd #10 had no response to the delivery and review request. CiCd owns confirming the `v6.9.2` selection, the delivery of the owned gitlink with the three FrontComposer presets, and the workflow references. The Architect and Release Owner still owe separate reviews of the exact projection. The approved order remains policy-only staging, coordinated selector move, hosted comparison and required affected-module results for the actual base and candidate, exact-pair owner acceptance, then separate policy-only retirement. The earlier failed comparisons and the local rehearsal retain their original scope. [Published Builds release](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.9.2) · [CiCd selector](https://github.com/Hexalith/Hexalith.CiCd/blob/dee6d59a1b20ec046a6a07093f6050907fa417f8/builds-version) · [Delivery and review request](https://github.com/Hexalith/Hexalith.CiCd/issues/10#issuecomment-7230442507) · [Approved recovery sequence](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)

**Readiness is no-go. Story 16.3 and Epic 16 remain in progress. G-3 remains open.** The November 30 plan remains superseded. After integration and recovery, the Release Owner with Architect involvement still needs a fresh, separately authorized preflight and timely exact-candidate Story 16.1 qualification. Story 16.3 then requires separate EventStore-maintainer, FrontComposer-maintainer and Release Owner decisions and the durable final Release Owner comparison. Story 16.2 remains closed as not invoked. [Adopted readiness requirements](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification)

## Local readiness after the committed dependency reseal — 2026-11-28

At `2026-11-28T08:36:26Z`, local `main` and cached `origin/main` were at `3297cbdc559f28a3250c97b963a820e06cd1700a`. The committed reseal `add44c91cb8d5877741112ac03247a9be4b823fa` changed the root package presets, ten gitlinks and the graph policy in the same commit. The root presets now select Memories `4.1.4`, Tenants `8.1.1` and Parties `4.0.2`. EventStore remains `5.6.0` in the root presets and the pinned catalog's default. The committed EventStore source pin is `b88c7a184f288a96fab9df78abdfd044812ed145`. The pinned CiCd tree `9ada4b8a87e128e1b811944e13d1e79017941446` selects Builds `v6.9.2` in `builds-version`. FrontComposer itself pins Builds `aebabdadadffa108801992253c7910f37437b115` and Platform `d72ec18aa07250f632e5e23a43f0fa79931fe71a`. Those revisions differ from both pins in the proposed `v6.9.2` transition. The workflow files are identical to those at `1997137d0de7dec2a0a6f592a4ae9ab85b11949b`. [Committed seal record](../../../../../eng/dependency-governance.md#2026-11-28-published-hexalith-package-cohort-and-module-sources)

Local `python3 eng/dependency_graph.py validate --commit 3297cbdc559f28a3250c97b963a820e06cd1700a` passed with 76 edges. The following local `python3 eng/dependency_graph.py diff --event push --event-base BASE --candidate COMMIT` checks replay the exact committed parent pairs. All ran under `run-with-temp`.

| Base | Commit | Result |
| --- | --- | --- |
| `ad278791dbfbeabc70ceb589c2512ac4325c158d` | `add44c91cb8d5877741112ac03247a9be4b823fa` | Exit 1. `consumer projection root source selectors changed`. |
| `add44c91cb8d5877741112ac03247a9be4b823fa` | `b5dc0ec5df2907f58e220facf5ea0749cdde99f9` | Exit 0. Zero dependency changes and affected modules. Digest `7a35fc84b9ec6d6d0e91968d1afe7fb0da005c5a263ed7839429278c2f82f9dd`. |
| `b5dc0ec5df2907f58e220facf5ea0749cdde99f9` | `3297cbdc559f28a3250c97b963a820e06cd1700a` | Exit 0. Zero dependency changes and affected modules. Digest `4a96fcd1f1cc9d27ad1a4c07d6560a3cb6147c357d35bfba4dd83e2e1c4343bf`. |

The passing pairs cover documentation commits after the selector move. Dependency recovery still needs the Architect and Release Owner's disposition for the refused selector comparison and the required hosted comparison and affected-module evidence for the actual recovery pair. The earlier rehearsal pertains to its own Builds and Platform revisions. [Adopted recovery rule](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)

`run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_mutation_triage.py` reproduced the `AttributeParser.cs` admission error on the current checkout, with exit 1, nine tests run and one setup error. The FrontComposer maintainer and Architect own its resolution. This observation uses local committed objects and local test results. Hosted outcomes and owner decisions for the new selection remain unverified here.

**Readiness remains no-go. Story 16.3 and Epic 16 remain in progress, with G-3 open and Story 16.2 closed as not invoked.** The November 30 plan remains superseded. After recovery and prerequisite integration, the Release Owner with Architect involvement owns a fresh, separately authorized preflight. G-3 requires timely exact-candidate Story 16.1 qualification, three separate migration decisions and the durable final Release Owner comparison. [Adopted readiness requirements](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification)

## Owner decisions on dependency recovery, mutation triage and retention — 2026-11-28

Jérôme Piquot (`jpiquot`) answered “I approve, authorize and accept” to the three numbered questions in this conversation. The first UTC observation after the response was `2026-11-28T08:41:36Z`. This is the receipt time. The three decisions apply in the capacities named in the questions. [Recorded owner authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

1. **Architect and Release Owner.** In both roles, retain the failed `ad278791dbfbeabc70ceb589c2512ac4325c158d` → `add44c91cb8d5877741112ac03247a9be4b823fa` comparison and prepare the local recovery proposal below. Recovery closes when the actual base and candidate pass hosted comparison and produce the required affected-module evidence.
2. **FrontComposer maintainer and Architect.** Investigate and repair the `AttributeParser.cs` mutation-triage admission failure as a separate change. Keep the existing admission check in place.
3. **Repository owner.** Accept `main` as the preservation location for the stopped November 17 attempt's preflight and stop records, subject to verifying their immutable GitHub links. GitHub returned the owning spec and matching headings at both exact commits. Local ancestry checks put both commits behind merge `66250f89230e1b261b51ce873c83d96176a9d325`, and GitHub's comparison of that merge against `main` returned the merge as the common base, with `main` ahead and zero commits behind. This satisfies the preservation condition for those two historical records. [Preflight record](https://github.com/Hexalith/Hexalith.FrontComposer/blob/264411d10d270ee566359cf1f6753d57223b4a9f/_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md#authorized-preflight-execution-and-stop--2026-11-16) · [Stop receipt](https://github.com/Hexalith/Hexalith.FrontComposer/blob/c52a1208f87f686dbbb762a831013b3096b100d9/_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md#human-stop-disposition-and-accepted-next-action--2026-11-16) · [GitHub ancestry comparison](https://github.com/Hexalith/Hexalith.FrontComposer/compare/66250f89230e1b261b51ce873c83d96176a9d325...main)

### Local dependency recovery proposal

1. Start from the actual FrontComposer event base at execution. The locally checked starting point is `3297cbdc559f28a3250c97b963a820e06cd1700a`, with Builds `aebabdadadffa108801992253c7910f37437b115`, Platform `d72ec18aa07250f632e5e23a43f0fa79931fe71a`, and a passing standalone graph check. Recover the approved current projection from that committed tree and recheck it if the base advances. Preserve the refused selector move and both documentation-only comparison results in the audit trail.
2. Have CiCd and the FrontComposer maintainer name the eligible Builds delivery revision and the resulting FrontComposer candidate inputs. The pinned CiCd selector names `v6.9.2`, while this FrontComposer base already selects a different Builds commit. Require the actual Builds and Platform gitlinks, root presets, compile links, inventory, source-file digests, consumer configuration, and catalog expectations for each endpoint. Use the earlier `v6.9.2` rehearsal as a checker fixture. Bind the proposal that goes to the Architect and Release Owner to the exact new projection and its catalog and workflow references.
3. After exact endpoint review, stage the directional authorization in a policy-only change with the original selection active. Run the ordinary push comparison against the actual parent. In a separate change, move only the selectors and consumer inputs covered by the authorization. Capture hosted PR/push comparison and all graph-selected affected-module results on the real transition pair. If the selected target already matches the active material inputs, bring that fact to the Architect and Release Owner for a recovery disposition under the adopted rule. A zero-change comparison supplies evidence for its own event.
4. After the Architect and Release Owner accept the exact evidence, retire the consumed authorization in a policy-only change and verify the successor. Then prepare a fresh, separately authorized Story 16.1 preflight after the mutation-triage repair and remaining readiness prerequisites. The three migration decisions still belong to that future qualified candidate. [Adopted transition and acceptance](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change) · [Story 16.1 readiness prerequisites](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification)

Story 16.3 and Epic 16 remain in progress. G-3 stays open.

## Mutation-triage repair and native gate status — 2026-11-28

The authorized successor validator and ledger separate the preserved historical receipts from current native IDs. Local fixture checks and publication tests passed. Both complete native mutation segments at `3297cbdc559f28a3250c97b963a820e06cd1700a` exceeded their score thresholds and their authenticated provenance and publication lineage verified. The local Happy-path run lasted longer than the hosted 360-minute limit. Strict report validation refused an additional timeout in each segment, and finite admission refused exactly 94 observations across 69 fresh identities. Their recorded historical bindings all matched. The new identities still require owner disposition. The approved dependency recovery and fresh exact-candidate qualification are also outstanding. Story 16.3 and Epic 16 remain in progress with G-3 open. [Mutation admission repair and verification](../../../../implementation-artifacts/spec-repair-source-tools-mutation-triage-admission.md#published-pair-and-successor-activation)

## Local reconciliation after the dependency and mutation changes — 2026-11-28

At `2026-11-28T16:50:44Z`, local `HEAD`, `main` and the cached `origin/main` ref resolved to `782e40e036d742b16579c876594395d3afdedb1e`. The committed EventStore source is `b88c7a184f288a96fab9df78abdfd044812ed145`, Builds is `aebabdadadffa108801992253c7910f37437b115` and Platform is `d72ec18aa07250f632e5e23a43f0fa79931fe71a`. Both committed standalone root EventStore presets and the pinned Builds empty default are `5.6.0`. The pinned CiCd tree `9ada4b8a87e128e1b811944e13d1e79017941446` selects Builds `v6.9.2`. The subsequently committed `5.7.0` allowance applies when an external umbrella catalog supplies that version. The observed local head is a repository snapshot. Candidate selection and per-project, configuration, framework and source/package evaluation remain part of the future authorized capture. [Committed package and projection records](../../../../../eng/dependency-governance.md#2026-11-28-eventstore-570-compatibility-in-umbrella-workspaces)

### Local dependency evidence

`run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/dependency_graph.py validate --commit 782e40e036d742b16579c876594395d3afdedb1e` passed with 76 edges. Each row below uses `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/dependency_graph.py diff --event push --event-base BASE --candidate COMMIT` with the committed first parent as the event base.

| Base | Commit | Local result |
| --- | --- | --- |
| `ad278791dbfbeabc70ceb589c2512ac4325c158d` | `add44c91cb8d5877741112ac03247a9be4b823fa` | Exit 1. `consumer projection root source selectors changed`. |
| `74320c80030d0819821d7f6aa6cfa94a26940195` | `4ea2d16590f43378218a2a2c9d571bf614968662` | Exit 1. `consumer Compile/ProjectReference configuration changed from its sealed source projection`. |
| `4ea2d16590f43378218a2a2c9d571bf614968662` | `1df797a868fc6c5fe29c6610ae91d1e1f6cd234d` | Exit 0. Zero dependency changes and zero affected modules. Evidence digest `998365f2cb1df34b050e7e79be71b90dca3a9e5d82736b3889295d43b9f8c1c0`. |
| `1df797a868fc6c5fe29c6610ae91d1e1f6cd234d` | `c9da9b17f5f487c21f770a026f16b680f7ec807d` | Exit 1. `consumer Compile/ProjectReference configuration changed from its sealed source projection`. |
| `c9da9b17f5f487c21f770a026f16b680f7ec807d` | `a3b198b9f1b16e72956c16f2a2c0aee19ffcfd08` | Exit 0. Zero dependency changes and zero affected modules. Evidence digest `0a189c09486e959b20d0838bedaf5eb69d6bf2baaf3782e2d3ba660e6b04f98b`. |
| `a3b198b9f1b16e72956c16f2a2c0aee19ffcfd08` | `c7ee2948635850c9dbc56eac2a12de82feb5152d` | Exit 0. Zero dependency changes and zero affected modules. Evidence digest `23978c215ddd5bc5f75c62d504144cb9a2f5f8df268c56e7145759fadf43be10`. |
| `c7ee2948635850c9dbc56eac2a12de82feb5152d` | `782e40e036d742b16579c876594395d3afdedb1e` | Exit 0. Zero dependency changes and zero affected modules. Evidence digest `6cc06facac2f02fa54a4f43f03b07fba41d70d4e632ce6a63a6de428ead28f51`. |

The two consumer-configuration refusals agree with the committed later-base activation records. Each passing comparison covers its own event. Dependency recovery remains open pending CiCd delivery coordinates, separate Architect and Release Owner disposition and acceptance, and the required hosted comparison and affected-module results for the actual recovery pair. Hosted state was outside this local check. [Recovery disposition and proposal](#owner-decisions-on-dependency-recovery-mutation-triage-and-retention--2026-11-28) · [Adopted recovery rule](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)

### Mutation prerequisites and owner handoff

The successor admission checker and ledger landed in `c7ee2948635850c9dbc56eac2a12de82feb5152d`. The native replay remains scoped to `3297cbdc559f28a3250c97b963a820e06cd1700a`, where strict validation refused one additional timeout per segment and finite admission refused 94 observations across 69 identities. The focused controls landed in `782e40e036d742b16579c876594395d3afdedb1e`. Their separate literal replay exercised 69 replacements and recorded 60 assertion failures, eight passing hash replacements and one namespace-collision timeout. The existing owner deferrals cover those nine cases on the stated terms. The FrontComposer maintainer and Architect still need authenticated native evidence for the changed tests, disposition of remaining gate refusals and hosted timing evidence, including the earlier Happy-path overrun. [Native replay and admission](../../../../implementation-artifacts/spec-repair-source-tools-mutation-triage-admission.md#published-pair-and-successor-activation) · [Focused controls and owner deferrals](../../../../implementation-artifacts/spec-source-tools-fresh-mutation-controls.md#owner-approved-deferrals)

After prerequisite integration, the Release Owner with Architect involvement owns a fresh, separately authorized preflight with an exact selected candidate, a named window and decision appointments, coordinated writer hold, reviewer capacity and authorized durable record storage. G-3 then requires timely exact-candidate Story 16.1 evidence, separate EventStore-maintainer, FrontComposer-maintainer and Release Owner decisions, and the durable final Release Owner comparison. The November 30 plan remains superseded and C's earlier approvals remain nonoperative. **Story 16.3 and Epic 16 remain in progress. G-3 remains open. Story 16.2 stays closed as not invoked.** [Adopted preflight requirements](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification)

## File List

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` — append local results and owner handoff.
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md` — append the current prerequisite summary.
- `_bmad-output/initiative-frontcomposer/deferred-work.md` — continue the existing G-3 residual.
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` — append a tracking comment.
- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md` — pre-existing planning adoption.
- `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md` — pre-existing planning adoption.
- `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` — pre-existing planning adoption.
- `_bmad-output/initiative-frontcomposer/archive-v6/epics.md` — pre-existing planning adoption.
- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze/sprint-change-proposal-2026-11-15-epic-16-tuple-freeze.md` — pre-existing planning adoption.
- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/legacy-evidence/epic-16-lineage-procedure-2026-11-15.md` — pre-existing candidate procedure.
- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md` — pre-existing planning adoption.

### Local verification

`run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -m unittest tests/eng/test_release_contract.py` passed 37 tests. The same invocation with `tests/eng/test_mutation_triage.py tests/eng/test_mutation_artifact_publication.py` passed 63 tests. These results check the local contract, admission fixtures and publication logic. The native and hosted prerequisites remain open.

The story artifact validator passed in its repository-wide mode. The first story-scoped run against `782e40e036d742b16579c876594395d3afdedb1e` reported seven inherited File List entries from earlier rounds. The story-scoped validator passed after the current File List identified those entries as pre-existing. The local scope and byte checks verified four append-only CRLF files, valid relative links, identical parsed sprint data and unchanged Story 16.1 and 16.2 bytes.

## Hosted prerequisite check — 2026-11-28

At `2026-11-28T17:30:59Z`, GitHub main was `782e40e036d742b16579c876594395d3afdedb1e`. Push CI `46166954911` attempt 1 passed, including dependency governance. The hosted graph and handoff identify the actual push base `a3b198b9f1b16e72956c16f2a0aee19ffcfd08` and the main commit above. They record zero changes and zero affected modules. Local replay of that exact pair matched the hosted evidence digest `c69544b03acb9e3b11fbad114645c3216569ae086be9f203be79f6425105f0fe`. The original selector comparison from `ad278791dbfbeabc70ceb589c2512ac4325c158d` to `add44c91cb8d5877741112ac03247a9be4b823fa` still requires recovery. GitHub listed zero workflow runs for that candidate at this check. [Push CI attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46166954911/attempts/1) · [Hosted graph artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46166954911/artifacts/15272757017)

Live CiCd main `307c641e7e5d3b9ebe775d57b3c507fdbab589f9` selects Builds `v6.9.2`. The delivery path and exact projection reviews remain pending in CiCd #10. Push Quality `46166954509` was in progress on the observed FrontComposer main. The latest Mutation and Property Nightly run was the failed scheduled run `46135463441` on `1df797a868fc6c5fe29c6610ae91d1e1f6cd234d`, before the new controls. Story 16.3 and Epic 16 remain in progress. G-3 is open. [CiCd selector](https://github.com/Hexalith/Hexalith.CiCd/blob/307c641e7e5d3b9ebe775d57b3c507fdbab589f9/builds-version) · [Delivery and review request](https://github.com/Hexalith/Hexalith.CiCd/issues/10#issuecomment-7230442507) · [Push Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46166954509) · [Last scheduled mutation run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46135463441)

## Native mutation dispatch and dependency recovery follow-up — 2026-11-28

Following the user's “do recommended” response, GitHub accepted a Mutation and Property Nightly dispatch on main at `2026-11-28T17:33:44Z`. Run `46171136100` reports exact head `782e40e036d742b16579c876594395d3afdedb1e` and started both native cohorts. Authentication, publication, strict report validation and finite admission results remain pending. The dispatch is a SourceTools prerequisite run. The separately authorized Story 16.1 preflight remains pending. [Native mutation run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/attempts/1)

The earlier successful hosted CI run `46126387397` covers `b5dc0ec5df2907f58e220facf5ea0749cdde99f9` → `3297cbdc559f28a3250c97b963a820e06cd1700a`. Its artifact contains zero changes, zero affected modules and the same digest as the local replay, `4a96fcd1f1cc9d27ad1a4c07d6560a3cb6147c357d35bfba4dd83e2e1c4343bf`. Hosted artifact `15258994737` independently confirms the later consumer-configuration activation pair, `4ea2d16590f43378218a2a2c9d571bf614968662` → `1df797a868fc6c5fe29c6610ae91d1e1f6cd234d`, with zero changes and affected modules. Both artifacts cover their own push bases. Recovery still needs a hosted forward selector comparison and its required affected-module results. [Post-selector CI artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46126387397/artifacts/15256560201) · [Consumer-configuration activation artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46134756509/artifacts/15258994737)

CiCd selected Builds `v6.9.2` in `c04cffb84883591d1189691dee529d0d9a7cada2`. That delivery commit has no FrontComposer update. FrontComposer already pins the published `v6.10.0` revision `aebabdadadffa108801992253c7910f37437b115`, a descendant of `v6.9.2`. Stable `v6.10.1` at `55d26d55dc7b27a6a274151e88fc5c7c816601a8` and `v6.11.0` at `388e2f73887dbac852fac21cd7f917ef38726eab` are forward releases with the same package catalog. They are leads for the delivery decision. [CiCd selection commit](https://github.com/Hexalith/Hexalith.CiCd/commit/c04cffb84883591d1189691dee529d0d9a7cada2) · [Active Builds tag](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.10.0) · [Forward release comparison](https://github.com/Hexalith/Hexalith.Builds/compare/v6.10.1...v6.11.0)

A disposable Release MSBuild evaluation replaced only the Builds checkout with exact `v6.10.1`. AppHost still evaluated in NuGet mode. The root presets held EventStore at `5.6.0`, Memories at `4.1.4`, and Parties at `4.0.2`. The unpinned Parties.Aspire value moved from `4.0.2` to `4.0.3`. The forward catalog also changes defaults masked by the root presets, including EventStore `5.7.0`, Memories `4.1.5`, Conversations `2.2.1` and PolymorphicSerializations `2.0.3`. The FrontComposer maintainer and CiCd should name the delivery revision and aligned presets, including the Parties pair and the separately qualified standalone EventStore posture, before the Architect and Release Owner review the complete projection. Then apply the adopted policy-only staging, coordinated move and separate retirement sequence. [New catalog](https://github.com/Hexalith/Hexalith.Builds/blob/55d26d55dc7b27a6a274151e88fc5c7c816601a8/Props/Directory.Packages.props) · [Delivery and review request](https://github.com/Hexalith/Hexalith.CiCd/issues/10#issuecomment-7230442507) · [Adopted recovery sequence](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)

Story 16.3 and Epic 16 remain in progress, with G-3 open.

## Builds delivery decision and hosted mutation check — 2026-11-28

### Delivery proposal for CiCd and the FrontComposer maintainer

CiCd #10 remains open with three comments. The latest asks for delivery and review of the earlier `v6.9.2` rehearsal. CiCd main `307c641e7e5d3b9ebe775d57b3c507fdbab589f9` still selects `v6.9.2` (`bb38c3e42f48f37de76c77983e4de83d99f619b7`) through selector commit `c04cffb84883591d1189691dee529d0d9a7cada2`. That delivery commit contains no FrontComposer change. Live FrontComposer main `782e40e036d742b16579c876594395d3afdedb1e` already pins Builds `v6.10.0` at `aebabdadadffa108801992253c7910f37437b115`. The issue and story contain no joint decision on a forward revision for FrontComposer, its workflow refs, the Parties pair or its standalone EventStore preset. [CiCd decision request](https://github.com/Hexalith/Hexalith.CiCd/issues/10#issuecomment-7230442507) · [Central selector](https://github.com/Hexalith/Hexalith.CiCd/blob/307c641e7e5d3b9ebe775d57b3c507fdbab589f9/builds-version) · [Selection commit](https://github.com/Hexalith/Hexalith.CiCd/commit/c04cffb84883591d1189691dee529d0d9a7cada2) · [FrontComposer main at the check](https://github.com/Hexalith/Hexalith.FrontComposer/tree/782e40e036d742b16579c876594395d3afdedb1e)

Propose the released Builds `v6.10.1` commit `55d26d55dc7b27a6a274151e88fc5c7c816601a8`. It is four commits ahead of the active Builds revision and carries the same package catalog as `v6.11.0`. Keep the observed Platform `d72ec18aa07250f632e5e23a43f0fa79931fe71a` and EventStore source `b88c7a184f288a96fab9df78abdfd044812ed145`. Include the four root preset updates below in the coordinated selector move. Use the exact Builds catalog for Parties.Aspire. Keep the currently used Builds workflow refs, subject to CiCd confirmation, including domain CI `7d2019adf4591a2c320a9288f76fc5f0f6905f65`, initialize-apt `f5a46e8a70a1893bc638fa5f488d57767fafdede`, prepare-domain-release `360a2b9c4e96809365a7de785be9a68152d5ac28` and the existing `@main` calls. [Stable Builds release](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.10.1) · [Exact Builds comparison](https://github.com/Hexalith/Hexalith.Builds/compare/aebabdadadffa108801992253c7910f37437b115...55d26d55dc7b27a6a274151e88fc5c7c816601a8) · [Proposed catalog](https://github.com/Hexalith/Hexalith.Builds/blob/55d26d55dc7b27a6a274151e88fc5c7c816601a8/Props/Directory.Packages.props)

| Release input | Observed base | Proposed |
| --- | --- | --- |
| Commons root preset | `3.0.4` | `3.0.4` |
| Conversations root preset | `2.2.0` | `2.2.1` |
| PolymorphicSerializations root preset | `2.0.2` | `2.0.3` |
| Standalone EventStore root presets `HexalithEventStoreVersion` and `HexalithCatalogEventStoreVersion` | `5.6.0` | `5.6.0` |
| Memories root preset | `4.1.4` | `4.1.5` |
| Tenants root preset | `8.1.1` | `8.1.1` |
| Parties root preset | `4.0.2` | `4.0.3` |
| Parties.Aspire from the Builds catalog | `4.0.2` | `4.0.3` |
| Verify and Verify.XunitV3 catalog expectations | `33.7.3` | `33.7.3` |

Both EventStore presets keep standalone Release on the sealed `5.6.0` cohort even though the proposed Builds catalog defaults to `5.7.0`. The published Parties.Aspire `4.0.3` declares EventStore.Aspire `5.6.0`. A disposable Release evaluation of AppHost, UI and SourceTools.Tests confirmed `UseNuGetDeps=true` and the versions in the table at both inputs. NuGet.org lists the proposed package versions checked, including the two Parties packages, Memories, Tenants, Conversations and PolymorphicSerializations. Full restores and builds on the actual recovery candidate are still required. [Standalone and umbrella EventStore record](../../../../../eng/dependency-governance.md#2026-11-28-eventstore-570-compatibility-in-umbrella-workspaces) · [Parties.Aspire package dependencies](https://www.nuget.org/packages/Hexalith.Parties.Aspire/4.0.3)

**Decisions and evidence.** The CiCd owner must confirm the exact owned gitlink delivery and workflow refs. The FrontComposer maintainer must approve the package presets, including the paired Parties versions and the standalone EventStore selection. Once they agree, derive the full base and candidate projections from committed inputs for separate Architect and Release Owner decisions. Include the Platform and Builds gitlinks, inventory, compile links and source-file digests, root selectors, consumer configuration, workflow/evaluator references and semantic catalog expectations. Reconfirm the actual event base after policy-only staging. Any evaluator change requires prior base-policy authorization. Capture the real PR and normal push graph comparisons for the selector move, with the full event-base and candidate SHAs, CI run and attempt, graph evidence digest, and `affected-module-results.json` for every module the graph selects, including the selected revision and Release NuGet restore/build results. The earlier comparison's zero affected modules and the rehearsal's Builds result each apply to their recorded pair. Architect and Release Owner acceptance of the actual hosted evidence precedes separate policy-only retirement and verification of its successor. [Adopted transition](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change) · [Hosted CI evidence steps](https://github.com/Hexalith/Hexalith.FrontComposer/blob/782e40e036d742b16579c876594395d3afdedb1e/.github/workflows/ci.yml)

### Native mutation run 46171136100, attempt 1

GitHub's attempt metadata, both native job records and the Happy-path artifact metadata identify head `782e40e036d742b16579c876594395d3afdedb1e` on `main`, dispatched at `2026-11-28T17:33:44Z`. At `2026-11-28T17:47:14Z`, the attempt was in progress and the lifecycle property job had passed. [Attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/attempts/1)

| Native cohort | Observed outcome | Artifact authentication, strict report validation and finite admission |
| --- | --- | --- |
| Happy-path | Job `141059594297` failed at `17:40:50Z`. Stryker exited 1 after 3m 52s because its initial test run failed `CommandFormValidationCompilationTests.EmittedValidationCompilesWithoutWarningsAgainstTheSupportedFramework(frameworkMajor: 10)`. The job ended in 7m 02s, with no hosted job timeout. | Worker private-tool provenance verification, publication preparation and upload passed. Downloaded artifact `15274550005` was verified against GitHub's ZIP digest and the manifest's provenance digest. The ZIP contains only the provenance receipt and publication manifest. No native report, score, strict report pass or finite admission was produced for this cohort. |
| Error-handling | Job `141059594066` passed tool and test builds and was still executing its mutation step, started at `17:36:41Z`. Its final status, score and any timeout were pending at the check. | Worker provenance verification, publication and upload were pending. GitHub listed no Error-handling artifact, and the paired strict and finite checks had yet to start. |

The Happy-path ZIP SHA-256 is `b116393b243a24fdf60d0be4fe25b2aa4964ca0c3971dc145779e68fe6e46564`. The downloaded provenance SHA-256 is `a6695bf1448f71965bc379a3b1d5e9e29cc8c6b717e22aed6ef456f6dc0aad19`. It matches the original and published hashes in the manifest, and the receipt binds the head and segment. The aggregate job had yet to start, so paired publication digest authentication, strict report validation and finite admission have no hosted outcome at this observation. The earlier local timeout and finite-admission results are retained at their own head. The FrontComposer maintainer and Architect still own the baseline failure and the remaining native evidence and gate dispositions. [Happy-path job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/job/141059594297) · [Happy-path artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/artifacts/15274550005) · [Error-handling job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/job/141059594066) · [Prior local replay](#mutation-prerequisites-and-owner-handoff)

**G-3 remains open.** Story 16.3 and Epic 16 remain in progress. Recovery and mutation follow-through precede a separately authorized preflight, timely Story 16.1 evidence on the exact candidate, separate decisions by the EventStore maintainer, FrontComposer maintainer and Release Owner, and the durable final Release Owner comparison. [Adopted readiness requirements](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification)

## Latest stable Hexalith package update — 2026-11-28

The user directed an update to the latest Hexalith package versions. NuGet.org lists the following latest stable versions for all 50 package IDs mapped to these eight properties in the released Builds catalog. This replaces the earlier proposal to keep standalone EventStore at 5.6.0. The candidate also advances the standalone version guard to 5.7.0. The umbrella guard continues to validate the version supplied by its own catalog. [EventStore.Aspire 5.7.0](https://www.nuget.org/packages/Hexalith.EventStore.Aspire/5.7.0) · [Catalog](https://github.com/Hexalith/Hexalith.Builds/blob/55d26d55dc7b27a6a274151e88fc5c7c816601a8/Props/Directory.Packages.props)

| Package family | Base | Latest stable target |
| --- | --- | --- |
| EventStore, including both standalone properties | `5.6.0` | `5.7.0` |
| Parties and Parties.Aspire | `4.0.2` | `4.0.3` |
| Memories | `4.1.4` | `4.1.5` |
| Conversations | `2.2.0` | `2.2.1` |
| PolymorphicSerializations | `2.0.2` | `2.0.3` |
| Commons | `3.0.4` | `3.0.4` |
| Tenants | `8.1.1` | `8.1.1` |

Retain the proposed Builds delivery at `v6.10.1` (`55d26d55dc7b27a6a274151e88fc5c7c816601a8`). Its catalog is byte-identical to the catalog in the newer Builds `v6.11.0`. The newer tag additionally changes the composition tooling consumed by AppHost. The package-only request needs the shared catalog. CiCd #10 is open and its central selector is still `v6.9.2`. [Builds v6.10.1](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.10.1) · [Builds release comparison](https://github.com/Hexalith/Hexalith.Builds/compare/55d26d55dc7b27a6a274151e88fc5c7c816601a8...388e2f73887dbac852fac21cd7f917ef38726eab) · [Delivery issue](https://github.com/Hexalith/Hexalith.CiCd/issues/10)

### Exact inputs for projection review

Derive the source endpoint from [the committed policy at FrontComposer main `782e40e036d742b16579c876594395d3afdedb1e`](https://github.com/Hexalith/Hexalith.FrontComposer/blob/782e40e036d742b16579c876594395d3afdedb1e/eng/dependency-graph-policy.json). Its committed graph validates with 76 edges. For the target, copy the Platform endpoint, replace the three fields below, and set the transition's `profiles` to an empty object. The target inherits the base Platform `d72ec18aa07250f632e5e23a43f0fa79931fe71a`, Platform inventory and source digests, compile links, consumer project, and catalog expectations. Use the workflow refs named in the preceding proposal, subject to CiCd confirmation. The EventStore source gitlink remains `b88c7a184f288a96fab9df78abdfd044812ed145` for this package update.

| Projection field | Base | Target |
| --- | --- | --- |
| `builds_commit` | `aebabdadadffa108801992253c7910f37437b115` | `55d26d55dc7b27a6a274151e88fc5c7c816601a8` |
| `root_selectors_sha256` | `05f67b86a15c0ab8e7ef6ad5ae4eef3aedce05234c31a21d6ed76bdad187c3e7` | `07baa0b90ac1c117fe06db37b5e1ac5e5d31b820c028c6bb50204f1dc2e5c1e0` |
| `consumer_configuration_sha256` | `03fc65cb0df4432b69572c482951249d7a12013934efd4ec2f0256be6b7ab584` | `498c852ddbb58cf3b6b4a6edc6ff282c94422f02387b9e08b2308af46952f511` |

The canonical SHA-256 of the proposed `consumer_projection_transition` is `dc814b29298d9e94444cef2f1019c33365bde125b8e694e657621248b14c0ffd`. The checker accepted its policy structure. Reproduce the target from the committed LF blobs by updating Conversations, PolymorphicSerializations, both EventStore properties, Memories and Parties in `Directory.Packages.props` (result SHA-256 `0a0b6f28287ab5a2b38a14b8c0227041bd7744e6b336271d82291f89149bcff5`). Update `_FrontComposerRequiredEventStore` and the preceding standalone-cohort comment in `Directory.Build.targets` from 5.6.0 to 5.7.0 (result SHA-256 `2cdc6ede9d5a9780447d0ee8b08c4b8910e1304d52aa4e1c69b70f6a347af5ea`). Use the Builds default for Parties.Aspire. The target Builds catalog SHA-256 is `9e3c366057740fa12826cb88b6fd3ecdebe07482adf765805fcc0241773cefad`. In `tests/eng/test_apphost_dependency_modes.py`, switch the standalone guard's accepted version to 5.7.0, reject 5.6.0, and update the nested guard invocation to 5.7.0. Keep the sibling-catalog cases.

### Rehearsal and delivery decision

A disposable checkout of those inputs passed Release NuGet restore and build of `Hexalith.FrontComposer.slnx` with `UseNuGetDeps=true`. The build used serialized MSBuild and `MinVerVersionOverride=6.3.0` for the archive checkout and reported zero warnings and errors. Three focused EventStore tests passed, covering the guard, explicit downgrade refusal and restore. The AppHost restore selected EventStore Aspire, Client, Contracts and ServiceDefaults at 5.7.0. A direct Release AppHost build failed on the UI and Counter source-only edges on both the base and target. The solution's Release configuration excludes those projects. This rehearsal leaves the source-mode host build and hosted affected-module evidence open.

CiCd must still confirm the exact delivery and workflow refs, and the FrontComposer maintainer must confirm the exact presets. The Architect and Release Owner must separately review the full transition before policy-only staging. The production MSBuild files, gitlinks and policy are at the active selection while those decisions are pending. Then capture the actual event-base and candidate SHAs, the passing hosted graph comparison and required affected-module results before retirement. The user’s package direction applies to these preparation inputs. G-3 remains open pending the separately authorized preflight, exact-candidate evidence, three separate migration decisions and the durable final Release Owner comparison. [Adopted directional transition](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)

The proposed Builds revision also passed its policy-defined Release NuGet restore and build of `Hexalith.Builds.slnx` in a disposable checkout, with zero build warnings and errors. The actual hosted graph-selected run is still required.

## Package presets and projection approvals — 2026-11-28

The user answered “approve” and confirmed “yes all” when asked whether the decision covered the FrontComposer maintainer, Architect and Release Owner capacities. The first UTC clock read after that confirmation was `2026-11-28T19:02:30Z`. These are the three decisions for the package update and projection review. [Recorded authority for jpiquot](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

| Signer and capacity | Decision |
| --- | --- |
| `jpiquot`, FrontComposer maintainer | Approve the exact latest-stable presets for Builds `v6.10.1` at `55d26d55dc7b27a6a274151e88fc5c7c816601a8`. Standalone EventStore is `5.7.0`, Parties and Parties.Aspire are `4.0.3`, Memories is `4.1.5`, Conversations is `2.2.1`, PolymorphicSerializations is `2.0.3`, Commons is `3.0.4`, and Tenants is `8.1.1`. |
| `jpiquot`, Architect | Approve the exact dependency projection transition with SHA-256 `dc814b29298d9e94444cef2f1019c33365bde125b8e694e657621248b14c0ffd`. |
| `jpiquot`, Release Owner | Approve the same exact projection transition in the Release Owner capacity. Acceptance of the real hosted selector move is still due after the comparison and affected-module evidence. |

The approvals refer to the [latest stable package selection](#latest-stable-hexalith-package-update--2026-11-28), the [exact projection inputs](#exact-inputs-for-projection-review), and the recorded Release restore, build and guard rehearsal. FrontComposer main `3dd88e7727c901906c7b3e8d84d930483060de51` carries those records. Its policy, package props, version guard, workflow files and gitlinks match `782e40e036d742b16579c876594395d3afdedb1e`. The exact local post-record push comparison passed with zero dependency changes and zero affected modules, evidence digest `ce3b2189f811f9c8744d95d1e56290461f0d73e2d351667f74f755fb0a825b5c`. The proposed transition digest reproduced against the current material inputs. [GitHub record commit](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3dd88e7727c901906c7b3e8d84d930483060de51)

CiCd #10 remains open and its central selector is `v6.9.2`. The CiCd owner still must confirm delivery of the exact Builds gitlink and the proposed current workflow refs before policy-only staging and the coordinated selector move. Recovery still requires the actual hosted graph comparison, affected-module results and their acceptance. Story 16.3 and Epic 16 remain in progress. G-3 remains open pending a separately authorized preflight, timely Story 16.1 evidence on an exact candidate, separate EventStore maintainer, FrontComposer maintainer and Release Owner migration decisions, and the final Release Owner comparison. [CiCd delivery issue](https://github.com/Hexalith/Hexalith.CiCd/issues/10)

## CiCd delivery confirmation — 2026-11-28

The user answered “Yes I confirm as CiCd owner.” The first UTC clock read after receipt was `2026-11-28T19:07:05Z`. This confirms the exact FrontComposer delivery of Builds `v6.10.1` at `55d26d55dc7b27a6a274151e88fc5c7c816601a8` with the existing workflow refs. Those include domain CI `7d2019adf4591a2c320a9288f76fc5f0f6905f65`, initialize-apt `f5a46e8a70a1893bc638fa5f488d57767fafdede`, prepare-domain-release `360a2b9c4e96809365a7de785be9a68152d5ac28`, and the existing `@main` calls. The confirmation covers the FrontComposer delivery named in the question. [Delivery issue](https://github.com/Hexalith/Hexalith.CiCd/issues/10) · [Prior approvals](#package-presets-and-projection-approvals--2026-11-28)

Use the approved transition SHA-256 `dc814b29298d9e94444cef2f1019c33365bde125b8e694e657621248b14c0ffd`. The forward move depends on the ordinary hosted policy-only staging comparison at the active selection. Capture actual hosted selector evidence for Architect and Release Owner acceptance before retiring the transition. G-3 remains open.

### Policy staging and committed-byte correction

The policy-only commit `6c83a10f558756425ec634be37d4a7c6f0c4fa9c` is on FrontComposer main with package selectors still at the original revisions. The ordinary local push comparison from `3dd88e7727c901906c7b3e8d84d930483060de51` passed with zero changes, zero affected modules and graph evidence digest `062ec7786e6442bf3f9c32e7d798845e2f7acab713352dfcff16fd737474247b`. [Hosted staging run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46179546995/attempts/1)

A disposable selector commit exposed a byte mismatch in the prior projection. Ordinary Git staging preserves the existing committed CRLF form of `Directory.Packages.props`, whose target SHA-256 remains `0a0b6f28287ab5a2b38a14b8c0227041bd7744e6b336271d82291f89149bcff5`. It stores `Directory.Build.targets` in LF form. The target guard blob SHA-256 is `d12430ea87345db544543147086593e5b1611c9ac85857cd2484da3ff4e8beb8`. The initial checker rejected the selector rehearsal with `projection transition consumer configuration differs from the selected endpoint`. No selector move reached main. The staged-policy correction changes the target consumer configuration digest to `2222c1017c645baa5e4730be7b5ac3675a2f7db344af07827139559122ca8336` and the resulting canonical transition SHA-256 to `a5d6843a2a4cb6dd919379481e10a6420ec1780ae78b90d3751773e882edc274`.

The corrected inputs passed disposable push and pull-request comparisons. Each reported two graph changes and selected Builds at the approved revision as the only affected module. The exact package versions, pinned delivery, workflow refs and root selectors match the earlier approvals. The Architect and Release Owner were asked to approve the corrected digest before replacing the staged policy.

### Corrected projection approval and policy push

The user answered “I approve” to the request for both Architect and Release Owner approval of the corrected transition SHA-256 `a5d6843a2a4cb6dd919379481e10a6420ec1780ae78b90d3751773e882edc274`. The first UTC clock read after receipt was `2026-11-28T21:58:59Z`. `jpiquot` approved the corrected projection as Architect and separately as Release Owner. The FrontComposer maintainer's package approval and the CiCd owner's delivery confirmation apply to the same package and workflow inputs. [Role authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

Initial policy CI `46179546995/1` passed. The published graph authenticates `3dd88e7727c901906c7b3e8d84d930483060de51` → `6c83a10f558756425ec634be37d4a7c6f0c4fa9c` and matches local digest `062ec7786e6442bf3f9c32e7d798845e2f7acab713352dfcff16fd737474247b`. The corrected policy-only commit is `f09470ccb976c788fbb3ceab2a378b201a1b42a5`. Its local push comparison from `6c83a10f558756425ec634be37d4a7c6f0c4fa9c` passed with zero changes, zero affected modules and evidence digest `9cf1f374d8e881f1e216541b702fbd66f726a5e16d0106fcbfbe08a69b3f9e59`. [Initial staging artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46179546995/artifacts/15277346968) · [Corrected staging CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46194341643/attempts/1)

## Final native mutation outcome for run 46171136100 — 2026-11-28

Attempt 1 completed with failure at `2026-11-28T20:36:31Z` on `782e40e036d742b16579c876594395d3afdedb1e`. Happy-path's initial .NET 10 compilation test failed, so the worker published only its provenance and manifest. Error-handling completed in 2h 55m 52s of Stryker time and scored `78.15%` against its `60%` threshold. Its report contains three mutant timeouts (`14191`, `14194`, `14597`). Both worker jobs finished within their hosted job time limits. [Attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/attempts/1) · [Happy-path job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/job/141059594297) · [Error-handling job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/job/141059594066)

Both workers passed their private-tool provenance checks. The aggregate passed worker publication digest verification. The downloaded worker and aggregate ZIP hashes match GitHub's artifact metadata, and all published worker members match the worker manifests. The aggregate strict report check refused exact private-tool provenance for both segments and the missing Happy-path JSON. It also rejected Error-handling's out-of-scope generator file, three untriaged timeouts and 756 unqualified CompileError entries. Finite admission refused Happy-path for the missing or ambiguous report. For Error-handling, it observed all 815 reviewed identities, admitted 551 recorded remaining problems and refused 10 fresh problem identities. The aggregate also failed the requirement that both worker jobs succeed. The FrontComposer maintainer and Architect own the remaining mutation disposition. G-3 remains open. [Aggregate job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/job/141108955441) · [Aggregate artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/artifacts/15279848840) · [Error-handling worker artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46171136100/artifacts/15279559138)

## Corrected policy verification and selector candidate — 2026-11-28

The corrected policy-only push passed hosted CI `46194341643/1` and its dependency-governance job. The downloaded graph artifact matched GitHub's ZIP digest and the local graph evidence digest `9cf1f374d8e881f1e216541b702fbd66f726a5e16d0106fcbfbe08a69b3f9e59` for `6c83a10f558756425ec634be37d4a7c6f0c4fa9c` → `f09470ccb976c788fbb3ceab2a378b201a1b42a5`, with zero changes and zero affected modules. [Corrected policy CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46194341643/attempts/1) · [Corrected policy graph artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46194341643/artifacts/15283586229)

The separate selector commit `453c0740fdca873f8dcd62e52180c4ca27edd574` applies the approved Builds pin, package presets, standalone EventStore guard and the guard's existing tests. Under the corrected policy, its exact local push and PR comparisons passed, each listing two graph changes and selecting Builds at `55d26d55dc7b27a6a274151e88fc5c7c816601a8` as the only affected module. The hosted PR uses the same material tree `7df6d8c84e8e07b359f313e545684bab8351fb57` at synthetic merge commit `3bd45febcd480b35356e991cb5d3057ee9fb4366`, with the corrected policy commit as its base. [Selector commit](https://github.com/Hexalith/Hexalith.FrontComposer/commit/453c0740fdca873f8dcd62e52180c4ca27edd574) · [Pull request #124](https://github.com/Hexalith/Hexalith.FrontComposer/pull/124) · [Selector PR CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195069351/attempts/1)

### Hosted pull-request comparison

PR CI `46195069351/1` passed dependency governance for `f09470ccb976c788fbb3ceab2a378b201a1b42a5` → `3bd45febcd480b35356e991cb5d3057ee9fb4366`. The artifact ZIP SHA-256 matched GitHub metadata. Its graph digest is `4f0e3f7d316b8a8bd45bd5916538bed2d9739df4945bd58a4e8f66d4d142d515`. It reports two changes, with only Builds `55d26d55dc7b27a6a274151e88fc5c7c816601a8` affected. The Release NuGet restore and build both exited 0, result digest `057f02b100fd385b9337457415efefb8117c5ba94f2836f55a6c0c8df78d945f`. The three focused EventStore guard and restore tests also passed locally on the selector commit. [PR CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195069351/attempts/1) · [PR artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195069351/artifacts/15283379140)

GitHub records `jpiquot` advancing main to the exact selector branch head `453c0740fdca873f8dcd62e52180c4ca27edd574` at `22:16:58Z` while the PR comparison was running. The PR's original title failed the separate Commitlint workflow. The title was corrected to the already validated Conventional Commit subject and the original check remains in history. Exact commit validation for main is tracked separately. [PR #124](https://github.com/Hexalith/Hexalith.FrontComposer/pull/124) · [Original PR Commitlint](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195069341/attempts/1) · [Selector push CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195858301/attempts/1)

### Main confirmation and pending push comparison

At `2026-11-28T22:31:55Z`, main and the local tracking ref pointed to the exact approved selector commit `453c0740fdca873f8dcd62e52180c4ca27edd574`. Push Commitlint `46195858276/1` passed. The ordinary push CI `46195858301/1` remained queued. The hosted PR artifact authenticates its own comparison. Architect and Release Owner acceptance of the actual push comparison and its affected-module results remains due before policy retirement. [Selector push CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195858301/attempts/1) · [Push Commitlint](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195858276/attempts/1)

### Hosted main push comparison and affected Builds result

Ordinary main push CI `46195858301/1` passed, including exact dependency governance job `141142864502`. The downloaded graph artifact `15283564833` matched GitHub's ZIP SHA-256 `434bf6396a9f7a9ec4f3e8ae86ab2c7a1890b9716f6e8b4e0e352b64e28042b6`. It authenticates the actual event base `f09470ccb976c788fbb3ceab2a378b201a1b42a5` and candidate `453c0740fdca873f8dcd62e52180c4ca27edd574`. Graph evidence digest `b850d3cbfc8c4d1e7e0e87fe0ea7dce390638a6b4c415c1660be38acab5548c0` matches the local exact-pair replay. The two graph changes select Builds alone at `55d26d55dc7b27a6a274151e88fc5c7c816601a8`. Both policy-defined Release NuGet restore and build exited 0, with affected-module result digest `186eec229ec0801582c172eb14bcb1e5f1473712d2af96ca8acd2a9774b6e90d`. Hosted CI also published the AD-13 handoff. GitHub main still names the exact selector commit. [Push CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195858301/attempts/1) · [Push graph artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195858301/artifacts/15283564833) · [Push handoff](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46195858301/artifacts/15284765174)

The Architect and Release Owner can now accept the exact hosted recovery evidence in their separate capacities. Then retire the consumed authorization in a policy-only change and verify its ordinary hosted comparison. The failed mutation gate still needs a separate maintainer and Architect disposition. G-3 remains open for a separately authorized preflight, timely Story 16.1 evidence on an exact candidate, three migration decisions and the final Release Owner comparison. [Hosted PR comparison](#hosted-pull-request-comparison) · [Final native outcome](#final-native-mutation-outcome-for-run-46171136100--2026-11-28)

## Hosted recovery acceptance and policy retirement — 2026-11-29

The user answered “i accept” to the request for acceptance as Architect and Release Owner. The first UTC clock read after receipt was `2026-11-29T04:09:18Z`. The decision applies in both capacities named in the request. [Role authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

| Signer and capacity | Decision |
| --- | --- |
| `jpiquot`, Architect | Accept the exact hosted dependency recovery comparison and affected Builds restore and build evidence. |
| `jpiquot`, Release Owner | Accept the exact hosted dependency recovery comparison and affected Builds restore and build evidence. |

Both decisions bind the push from `f09470ccb976c788fbb3ceab2a378b201a1b42a5` to `453c0740fdca873f8dcd62e52180c4ca27edd574`, CI `46195858301/1`, graph digest `b850d3cbfc8c4d1e7e0e87fe0ea7dce390638a6b4c415c1660be38acab5548c0` and affected-module digest `186eec229ec0801582c172eb14bcb1e5f1473712d2af96ca8acd2a9774b6e90d`. The hosted PR comparison supports the same material transition on its own event coordinates. Builds `55d26d55dc7b27a6a274151e88fc5c7c816601a8` passed both hosted Release steps. These receipts authorize retirement of the consumed policy transition in a policy-only change. [Accepted hosted main evidence](#hosted-main-push-comparison-and-affected-builds-result) · [Supporting PR evidence](#hosted-pull-request-comparison)

Story 16.3 and Epic 16 remain in progress. The mutation finding and separately authorized preflight remain prerequisites for timely exact-candidate Story 16.1 evidence, the three migration decisions and the final Release Owner comparison. G-3 remains open. [Mutation outcome](#final-native-mutation-outcome-for-run-46171136100--2026-11-28)

### Hosted verification of the retired policy

Policy-only commit `2abe157dbb4ef3b44d0211901c0bb5e0b5009982` replaces the active Platform consumer projection with the accepted target and removes the consumed transition. It changes only `eng/dependency-graph-policy.json`. Standalone committed-policy validation passed with 76 edges. Hosted CI `46223593435/1` and dependency-governance job `141225154919` passed. The hosted artifact authenticates `453c0740fdca873f8dcd62e52180c4ca27edd574` → `2abe157dbb4ef3b44d0211901c0bb5e0b5009982`, reports zero changes and zero affected modules, and matches local evidence digest `50688a9fb92cf251e48bfcef8d1c7234f84754a45647509a9d3199a70d01dfad`. The downloaded ZIP matches GitHub's SHA-256 `44fa929c07a29e03958b647a9cdb58d9f816152cc2ac346cd1f685956663a25b`. GitHub main points to the retirement commit. [Policy retirement](https://github.com/Hexalith/Hexalith.FrontComposer/commit/2abe157dbb4ef3b44d0211901c0bb5e0b5009982) · [Hosted retirement CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46223593435/attempts/1) · [Authenticated graph and affected-module evidence](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46223593435/artifacts/15295800084)

Dependency recovery is complete. G-3 remains open for the separate mutation disposition, authorized preflight, timely exact-candidate Story 16.1 evidence, three migration decisions and the final Release Owner comparison.

## Local readiness check after the November 30 gitlink moves — 2026-12-01

Jérôme Piquot (`jpiquot`) chose the recommended local readiness record in this conversation. The first UTC clock read after the answer was `2026-12-01T08:03:57Z`. The choice authorizes this `_bmad-output/` record only. It is not a migration, dependency recovery or mutation decision. This check made no Git mutation and no remote read. Hosted CI state was outside it.

### Dependency governance regression on main

Local `HEAD` and `main` resolved to `408c7c5692e85e88f9e6d2aeb3c9bb1cc129f246`. The cached `origin/main` ref fast-forwarded by a fetch at `2026-12-01T07:54:33Z` to `0903dcf878efced8213f946afdc2d99d482353e4`, one commit ahead. That commit moves both standalone EventStore presets behind an `Exists('$(Hexalith1BuildPackageProps)')` condition and updates only the Platform `consumer_configuration_sha256` in `eng/dependency-graph-policy.json`. The committed policy was otherwise unchanged since `5780cede7b2f9b944e36b2d03a5e2d6d70b61e38`. That commit retired a later Builds `4fb65c16f5129bea6024f3ac554b39520c7cfcd9` projection transition on 2026-11-29. Story 16.3 holds no owner receipt for the five policy commits after the [recorded retirement](#hosted-verification-of-the-retired-policy) (`49d7a9f7`, `e7d24913`, `72ea0c28`, `5780cede`, `0903dcf8`). This record makes no finding about their authorization.

The `/pushall` commit `03402b2ff504bb6be62f0f5f90658970e1a7638e` (`2026-11-30T08:32:52Z`) moved nine gitlinks (AI.Tools, Builds, CiCd, Commons, EventStore, Memories, Platform, PolymorphicSerializations and Tenants), including the three projected below, without a projection transition. Every later first-parent commit checked fails standalone validation with `consumer source projection owner pin changed` for Platform.

| Commit | Builds | EventStore | Platform | Local `validate` |
| --- | --- | --- | --- | --- |
| `5780cede7b2f9b944e36b2d03a5e2d6d70b61e38` | `4fb65c16f5129bea6024f3ac554b39520c7cfcd9` | `0eaa531adf6b0442644287c1268c643706d80b54` | `76e6349967f4166f1e384ec65219e601e7c3ae27` | Pass, 76 edges |
| `03402b2ff504bb6be62f0f5f90658970e1a7638e` | `44d4b997bd890172dadebd6082c76d75434115c0` | `93e9466e80ca3b32db8d1a81e478cf827be1418b` | `3740f9494861f7b085a0f7fac511a7c463b61325` | Exit 1 |
| `57b81579dd0d8e38d97c18284863367019c2713f` | `dd4b4864bc44cdde05e9273b1654eeaef56befde` | `37b6df55d9f140cb3594d781e4f773eb1f8fb8a8` | `3740f9494861f7b085a0f7fac511a7c463b61325` | Exit 1 |
| `408c7c5692e85e88f9e6d2aeb3c9bb1cc129f246` | `6d560cb3726c95ce3d2a574cb2bf692d8dda6223` | `02b58fc3fa2bc3cfd6a29dc3f3625ec10f6893a2` | `e1be7961807b90743f46f5cb88c44540e200e258` | Exit 1 |
| `0903dcf878efced8213f946afdc2d99d482353e4` | `6d560cb3726c95ce3d2a574cb2bf692d8dda6223` | `02b58fc3fa2bc3cfd6a29dc3f3625ec10f6893a2` | `e1be7961807b90743f46f5cb88c44540e200e258` | Exit 1 |

The parent `b153d88e1f34cfbcf517dd3c68eb4163f240f179` passes. Ordinary push comparisons with the committed first parent as event base fail with the same Platform error for `03402b2f`, `b75bcdf5`, `408c7c56` and the EventStore selection commit `d1a6f9f7`. `b153d88e` carries the `5780cede` pins, `b75bcdf5` and `d1a6f9f7` carry the `57b81579` pins, and a push comparison whose event base already fails names that base's Platform pin, so the `408c7c56` comparison reports `3740f949`. Each row used `env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 eng/dependency_graph.py validate --commit COMMIT` or `diff --event push --event-base PARENT --candidate COMMIT` with full SHAs.

### EventStore selection and mutation inputs

`d1a6f9f79053ad552d17e27e8e58a675e79e5c16` (`2026-11-30T15:28:43Z`) selects EventStore `5.8.0` for both standalone presets and the build guard, replacing `5.7.1`. The guard accepts `5.8.0` in addition to its earlier versions. Any future standalone candidate therefore differs from the `5.7.0` cohort accepted on 2026-11-28 and from every earlier recorded tuple; since `0903dcf8`, the `5.8.0` presets apply only when `references/Hexalith.Builds/Props/Directory.Packages.props` exists, and umbrella builds use their own catalog. `8fb1a368e97087056f21bc81208a9cf18ad33b55` restores the SourceTools `AttributeParser.cs` mutation inputs after the HFC1002 suppression changes (DW-1754, DW-1755). No disposition of [mutation run `46171136100`](#final-native-mutation-outcome-for-run-46171136100--2026-11-28) is recorded. `AttributeParser.cs` at `HEAD` `0903dcf8` is byte-identical to the run head `782e40e036d742b16579c876594395d3afdedb1e`, but `git diff --stat 782e40e036d742b16579c876594395d3afdedb1e HEAD -- src/Hexalith.FrontComposer.SourceTools` reports 12 changed files, so the FrontComposer maintainer and Architect decide whether disposition needs a fresh native run.

### Owner routing

- **Architect and Release Owner:** dispose of the governance regression that `03402b2f` introduced and that later gitlink moves, including Platform `e1be7961` in `408c7c56`, carried to current main. Recovery closes only with a passing actual base and candidate hosted comparison and the required affected-module evidence. [Adopted recovery rule](../../../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md#1-admit-a-platform-revision-change)
- **FrontComposer maintainer and Architect:** dispose of the failed native mutation gate.
- **Release Owner with Architect involvement:** after both, own a fresh, separately authorized preflight on an exact candidate. [Adopted readiness requirements](../../../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#32-proposed-readiness-gate-before-qualification)

**Readiness is no-go. Story 16.3 and Epic 16 remain in progress. G-3 remains open. Story 16.2 stays closed as not invoked.** G-3 then requires timely Story 16.1 evidence on the exact candidate, separate EventStore-maintainer, FrontComposer-maintainer and Release Owner decisions, and the durable final Release Owner comparison.

## Tasks & Acceptance — local readiness check (2026-12-01)

- [x] `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md`: append one dated section summarizing the regression, the EventStore `5.8.0` selection and the owner routing, linking to [this record](#local-readiness-check-after-the-november-30-gitlink-moves--2026-12-01) as `spec-16-3-approve-or-reject-the-exact-runtime-migration.md#local-readiness-check-after-the-november-30-gitlink-moves--2026-12-01`. Match the existing section style. Append only.
- [x] `_bmad-output/initiative-frontcomposer/deferred-work.md`: append one dated `## Epic 16 ...` entry continuing the existing G-3 residual, in the format of the 2026-11-28 entry (`source_spec`, `summary`, `evidence`). Append only.
- [x] `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`: append dated comment lines naming this record, the failing commits, owners and unchanged states. Update the `last_updated` header comment and value to this run's UTC time. Change no YAML semantic state: 16.1 and 16.2 done, 16.3 and Epic 16 in-progress.
- [x] Re-run the recorded `validate` and push `diff` commands and confirm each outcome. Run `python3 eng/validate-story-artifacts.py` in repository-wide and story-scoped modes. Check CRLF, append-only diffs, relative links and parsed sprint data. Record actual results under `### Local verification` in this round's File List. Add no schema, validator, workflow or test.

**Acceptance criteria**

- Given the four changed files, when diffed against `HEAD`, then only appended bytes and `last_updated` change, every file stays CRLF and Story 16.1 and 16.2 bytes are unchanged.
- Given the recorded graph commands, when re-run on the same commits, then their exit codes and errors match this record.
- Given `../../../archive-v6/sprint-status.yaml`, when parsed, then every value other than `last_updated` equals its `HEAD` value.

## File List — local readiness check (2026-12-01)

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` — append the readiness record.
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md` — append the summary.
- `_bmad-output/initiative-frontcomposer/deferred-work.md` — continue the G-3 residual.
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` — append a tracking comment.

### Local verification

Checked by `2026-12-01T08:11:23Z`. A concurrent `git pull --no-edit` fast-forwarded local `main` from `408c7c5692e85e88f9e6d2aeb3c9bb1cc129f246` to `0903dcf878efced8213f946afdc2d99d482353e4` at `2026-12-01T08:06:44Z`, after the record above was written. That pull changed only `Directory.Packages.props` and `eng/dependency-graph-policy.json`, so the four files' `HEAD` bytes are the same at both commits. This verification made no Git mutation and no remote read. The graph tool's network paths are limited to its `acquire` subcommands.

Every recorded graph command was re-run under `run-with-temp` with the same full SHAs, and each outcome matched. `validate` passed with 76 edges at `5780cede7b2f9b944e36b2d03a5e2d6d70b61e38` and `b153d88e1f34cfbcf517dd3c68eb4163f240f179`. It exited 1 with `consumer source projection owner pin changed` for Platform `3740f9494861f7b085a0f7fac511a7c463b61325` at `03402b2f` and `57b81579`, and for Platform `e1be7961807b90743f46f5cb88c44540e200e258` at `408c7c56` and `0903dcf8`. The push comparisons for `03402b2f`, `b75bcdf5`, `408c7c56` and `d1a6f9f7`, each against its committed first parent, exited 1 with the same error for Platform `3740f9494861f7b085a0f7fac511a7c463b61325`. All 90 first-parent commits after `b153d88e` through `0903dcf8` fail `validate` with that error. `git ls-tree` matches all 15 gitlinks in the table, and `03402b2f` moves nine gitlinks.

`python3 eng/validate-story-artifacts.py` passed in repository-wide mode. The story-scoped run with `--story` and `--base HEAD` passed. The frontmatter-baseline form still exits 1 for unrelated main changes since `695d23149c56a6104e81d23a54116b4fb914df95`, as the earlier rounds recorded. `git diff --check` passed.

Read-only byte checks compared the working tree with `git cat-file --filters` output at `HEAD`. Exactly the four File List paths changed, and nothing is staged. In the spec, context and ledger, the `HEAD` bytes are an unchanged prefix. In `sprint-status.yaml`, they are a prefix apart from the `last_updated` header comment and value, now `2026-12-01` and `12-01-2026 08:10`. Its parsed data equals `HEAD` apart from `last_updated`: 16.1 and 16.2 are done, and 16.3 and Epic 16 are in-progress. All four files are CRLF with final newlines, and the added text has no trailing whitespace. The added text contains seven relative links with six distinct targets; three of them point to this record, so they resolve to five distinct anchors, and every target and anchor resolves. Story 16.1 and 16.2 bytes equal `HEAD`. Story 16.1 SHA-256 is `f2754e0e24d56913ea757054f54ea77604eeba3000317abfe1040c73a61b651c`. The ten index gitlinks equal `HEAD`. No schema, validator, workflow or test was added.

## Review Triage Log — local readiness check (2026-12-01)

The review covered this round's working-tree diff against `HEAD` `0903dcf878efced8213f946afdc2d99d482353e4`. The diff from the frontmatter `baseline_commit` covers 895 files of unrelated main history. The verification-gap layer reported no gaps.

| ID | Verdict; route | Evidence |
| --- | --- | --- |
| LR-1 | false | The `status: 'in-review'` line is the workflow's review marker. It was written after the verification checked at `08:11:23Z`, and the round closes with `in-progress`, which matches sprint tracking and the record. Reported by all three layers. |
| LR-2 | low; patch | `0903dcf8` also edits the policy. The unreceipted list now names five commits. |
| LR-3 | low; patch | The table omitted the pins of `b153d88e`, `b75bcdf5` and `d1a6f9f7`. A sentence now maps them to the `5780cede` and `57b81579` rows. |
| LR-4 | low; patch | The `408c7c56` push comparison reports `3740f949`. The record now explains that a comparison whose event base already fails names that base's Platform pin. |
| LR-5 | low; rejected | The per-commit command and the 90-commit count are recorded. A loop listing adds no evidence. |
| LR-6 | false | The fetch at `07:54:33Z` (`fetch --all --no-write-fetch-head` in the reflog) and the pull at `08:06:44Z` came from another process. This round ran neither, and the verification records the `HEAD` move. |
| LR-7 | low; patch | The context summary now says the push comparisons were local and that hosted CI state was not checked. |
| LR-8 | low; patch | The nine gitlinks moved by `03402b2f` are now named. |
| LR-9 | low; patch | The EventStore conclusion is now limited to standalone candidates and notes the `0903dcf8` condition. |
| LR-10 | low; patch | The record now states that `AttributeParser.cs` matches the run head and that 12 SourceTools source files differ. The FrontComposer maintainer and Architect decide whether a fresh native run is needed. |
| LR-11 | false | Every earlier Story 16.3 receipt uses this convention: an answer in this conversation plus the first UTC clock read after it. |
| LR-12 | low; rejected | Two `### Local verification` headings exist, but nothing links to either, and this round's task named the heading. |
| LR-13 | low; rejected | The ledger entry follows the 2026-11-28 format and links the full record. |
| LR-14 | low; patch | Routing scoped to `03402b2f` could leave the later Platform move in `408c7c56` unowned. The spec, context and ledger now cover the later moves through current main. |
| LR-15 | low; patch | "Seven relative links, all unique" was false. It now reads six distinct targets. |

No finding was deferred. The lifecycle stays `in-progress` rather than `done`, because the frozen intent requires three migration decisions on a qualified tuple and G-3 is open.

## Owner decisions, record push, fresh mutation run and draft recovery proposal — 2026-12-01

Jérôme Piquot (`jpiquot`) answered “I approve and authorize”. Asked for the scope, he selected “All three above, each in its named role”. The first UTC clock read after that answer was `2026-12-01T08:38:53Z`. [Role authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

| Signer and capacity | Decision | Action taken |
| --- | --- | --- |
| `jpiquot`, repository owner | Push the local record commit `96f54f2f49a4782e01f76760e9898062663dd246` to `origin/main`. | Fast-forward `0903dcf8..96f54f2f`. The push printed no bypassed-rule line. |
| `jpiquot`, Architect and Release Owner | Authorize a draft dependency-recovery proposal for the current pins, with exact projection digests and a disposable local trial. It edits no policy. The projection needs separate approval. | The draft below. The real working tree, index and refs were unchanged. |
| `jpiquot`, FrontComposer maintainer and Architect | Dispose of failed run `46171136100` by requiring a fresh native run, and authorize a Mutation and Property Nightly dispatch on current main. | Dispatched at `2026-12-01T08:39:27Z` as run `46608940650`, on head `96f54f2f49a4782e01f76760e9898062663dd246`. |

### Fresh mutation run 46608940650

Both SourceTools mutation segments were in progress at `2026-12-01T09:05:18Z`. The `lifecycle-properties` job had already failed in Release NuGet restore with `NU1109`. `Hexalith.Commons.UniqueIds` is downgraded from `3.0.5` to the central `3.0.4`, because EventStore `5.8.0` packages require `>= 3.0.5`. The failure affects `Hexalith.FrontComposer.UI.Tests`, `Hexalith.FrontComposer.CounterFixture` and `Hexalith.FrontComposer.AppHost`. NuGet.org lists `Hexalith.Commons.UniqueIds` `3.0.5`, and the root `HexalithCommonsVersion` preset is `3.0.4`. The scheduled runs `46252448933` (2026-11-29, `fc0bdb93`) and `46411437401` (2026-11-30, `57b81579`) also failed. They were not analyzed. [Fresh run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650) · [Lifecycle job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/job/142508870381)

### Draft recovery proposal (local rehearsal)

All results come from a disposable worktree at `96f54f2f`. Rehearsal commit SHAs and evidence digests are synthetic. Transition SHA-256 values, the canonical digest of the `consumer_projection_transition` object, depend only on content and reproduce. The current checker still passes `b153d88e1f34cfbcf517dd3c68eb4163f240f179` with 76 edges.

**Why main fails.** For main to validate, four Platform projection fields must change. They are `owner_commit` (`76e63499` → `e1be7961807b90743f46f5cb88c44540e200e258`), `inventory_sha256` (→ `01d292900be9749fbfbeadc39c03c853af7d98a12e6f160949c2a0d41a777abc`, with Platform's nested CiCd and EventStore edges moved), `builds_commit` (`4fb65c16` → `6d560cb3726c95ce3d2a574cb2bf692d8dda6223`) and `root_selectors_sha256` (→ `7f803b50a5b2935bb77174f73568bdb105b33c14c8b9b3acc7dc419d234545c5`). Ten root gitlinks moved since `b153d88e`. Parties moved separately in `f9bde5e2`. Two further blockers apply:

- **Builds catalog.** Every Builds pin since `/pushall` contains Builds `750e98c7`. Its `Choose`/`When` fixture block makes the `frontcomposer-catalog-v1` profile report two `HexalithEventStoreVersion` declarations. Admitting Builds `6d560cb3` without a checker change needs a weakened profile override.
- **Size ceiling.** The policy's `max_contract_tree_blob_bytes` is `16777216`. Builds `Tools/package-version-audit.json` is 19,438,262 bytes at `4fb65c16` and 19,547,788 at `6d560cb3`. Affected-module builds that materialize a nested Builds tree are therefore refused.

**Unavoidable failing push.** `diff` collects the event base under the base's own policy. Any comparison whose base is `96f54f2f` fails on the Platform owner pin. Without a checker change, which the adopted rule treats as self-authorization, recovery starts with one failing hosted push.

| Path and target | Transition SHA-256 | Rehearsed outcome |
| --- | --- | --- |
| A: policy-only staging on main, exact current pins | `3e1b6024c1fcd5beb056f7716846be30ed1039389053bacb6ddf4bc7dfd43646`, or `4531227245893129ee6083a9bc56596935023ebe16a4fc62d3ce71b57d9832af` with the profile override | The staging push fails from `96f54f2f`. No forward comparison or affected-module evidence results. The override becomes permanent at retirement. |
| B1 + L + T2: restore all ten governed pins, raise the ceiling to `33554432`, then move to current pins with Builds held at `4fb65c16` | `9ea6f255d650d65c886364c3d9396a9df9112a68fc76fb86a08efdf1030a3e5c` | 74 changes and nine modules. Parties `a4c1f5a7` and Tenants `a8a1c272` fail Release build on materialization gaps, which the governed pins share. |
| **B1 + L + T3**: as T2, with Parties `11f8a6cb` and Tenants `b5cce6f8` kept at governed pins | `a32845ae23c86af4707502ecebb4eac9b0faa1f665f8ec504826c4a082b082ee` | Every comparison after B1 passes. 51 changes and seven modules. Commons, EventStore, Memories and PolymorphicSerializations pass restore and build, and the other three are evidence-only. Retirement passes with zero changes. |

The rehearsal used a warm local NuGet cache. It did not run FrontComposer's own Release build, tests, `quality.yml` or networked `acquire`. The fresh run's `NU1109` shows that the current root presets do not restore. T3 keeps the EventStore `5.8.0` presets, so it also needs a Commons preset decision, for example `3.0.5`, or a different EventStore preset. Five policy commits after the recorded retirement have no Story 16.3 owner receipt: `49d7a9f7`, `e7d24913`, `72ea0c28`, `5780cede` and `0903dcf8`.

**Recommendation and decisions.** The draft recommends B1, then L, then policy-only staging of T3, a separate selector move, hosted acceptance and policy-only retirement. Builds `6d560cb3` and the forward Parties and Tenants pins become later, separate transitions. Before anything lands on main, the following decisions are needed:

- **Architect and Release Owner:** accept the one failing restore push in advance, choose and approve the exact transition SHA-256, and approve the ceiling raise.
- **FrontComposer maintainer:** approve reverting the ten gitlinks, the T3 set and the Commons/EventStore package presets.
- **CiCd owner:** confirm Builds stays at `4fb65c16` and CiCd moves to `1a324ddd`, with unchanged workflow refs.

Readiness is no-go. Story 16.3 and Epic 16 remain in progress. G-3 remains open. Story 16.2 stays closed as not invoked.

## Recovery approvals and hosted execution through the selector move — 2026-12-01

### Receipts

The UTC time on each row is the first clock read after the answer. [Role authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

| Receipt | Signer and capacity | Decision |
| --- | --- | --- |
| `2026-12-01T09:15:03Z` | `jpiquot`, repository owner | Push record commit `96a0572d18898953c76b6f4734196d112c0e9fa2`. Done as fast-forward `96f54f2f..96a0572d`. |
| `2026-12-01T09:22:30Z` | `jpiquot`, Architect, Release Owner and FrontComposer maintainer | Choose the recommended direction: restore the governed pins, raise the ceiling, then move to the narrower T3 target with the Commons `3.0.5` preset. |
| `2026-12-01T09:46:13Z` | `jpiquot`, in each named capacity | Approve the exact recovery. As Architect and Release Owner: accept the failing restore push in advance, the ceiling raise to `33554432` and transition SHA-256 `c6ac624193233ad52503d2b682545336c71347028ff90e73b066c874b79dc3d4`. As FrontComposer maintainer: the ten-gitlink revert, the T3 set with Builds, Parties and Tenants at governed pins, Commons `3.0.5` and EventStore `5.8.0`. As CiCd owner: Builds returns to `4fb65c16` and CiCd ends at `1a324ddd`, with unchanged workflow refs. As repository owner: commit and push steps 1 to 4 one at a time. Acceptance of the hosted evidence before retirement stays a separate decision. |

A rehearsal on base `96a0572d` produced the approved digests. Each real commit was built with `git commit`, and its tree was checked to equal the rehearsal tree before the push. The staged transition's canonical SHA-256 was recomputed from the committed policy and equals the approved value. `Directory.Packages.props` is the committed CRLF blob `fecd319b8a804403345b7de088deb0fa2dd86a4f`.

The rehearsal corrected one earlier statement. The `NU1109` failure comes from the lifecycle job's bare `dotnet restore Hexalith.FrontComposer.slnx` (`.github/workflows/mutation-property-nightly.yml` line 266). That restore runs in Debug source mode, where the EventStore source projects receive Commons `3.0.5` from Builds `6d560cb3`. Builds `4fb65c16` alone removes it. At the target tree, the source-mode graph mixes EventStore source projects labelled `5.7.1` with the `5.8.0` Contracts package. The Debug build passes.

### Hosted results

| Step | Commit on main | Change | CI run, dependency-governance job | Result |
| --- | --- | --- | --- | --- |
| 1. Restore | `55b160fefc3f751b88da61fbbff888cf851394f2` | Ten gitlinks back to the `b153d88e` pins | `46620019556`, `142551456385` | Failed as accepted: `hexalith.platform@e1be7961…: consumer source projection owner pin changed`. Build-and-test passed. Local `validate` passed with 76 edges. |
| 2. Ceiling | `05dbb893d3c91874504dfb590fac3a11b6c245f0` | Policy blob `761cb9a5e9deca569fc45e7144e4e0b22e457965` | `46621725358`, `142559879487` | Passed. Local push evidence `f90b0f24f7761bfc7b06dccb4d125b5cc7173935e8a0ed037f8e96862f8d0438`. |
| 3. Stage | `b345bea00b0995c30a73641e559c09a6f86b1245` | Policy blob `91d35c7251617a991fa6ea2bd1a5be195688efc5` | `46624168148`, `142564999873` | Passed. Local push evidence `b0d631cc8e27f0d0160d5d6cef9615ee493d197f8be1d12d0631597fc62cb4fc`. |
| 4. Selector move | `d1cc6fb38eecf28c2630fef264f1c1f8002ec676` | Seven gitlinks forward plus Commons `3.0.5` | `46625898965`, `142571965420` | Passed. Details below. |

The step 4 graph artifact `15478315922` authenticates push `b345bea0` → `d1cc6fb3` with 51 changes and seven affected modules. Its graph evidence digest `f613259867ae870d0531cc10fbbbfa29cccd2115273c0e04f322bbb3a262a009` matches the local replay, and the downloaded ZIP matches GitHub's SHA-256 `ebb90d3f60af99692394867d9080b907d2eeab583e7974f19d5eb9d76a2bbb1d`. Commons `15c616ed`, EventStore `02b58fc3`, Memories `85b44f31` and PolymorphicSerializations `225b7ddf` each exited 0 for Release restore and build. AI.Tools, CiCd and Platform are evidence-only. The affected-module result digest is `8a49678729460691f7612a184cde09103ed0f9072f14caf46a4d56767fdaa91e`. [Selector push CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46625898965/attempts/1) · [Graph artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46625898965/artifacts/15478315922)

### Pending

- **Architect and Release Owner:** accept the hosted step 4 evidence in separate capacities. Then a policy-only retirement can follow, rehearsed as policy blob `192cb1953f2ed972183a426e81f87136ad26dc5e`, together with its hosted verification.
- **Later separate transitions:** Builds `6d560cb3` needs a reviewed checker admission of its catalog fixture block. Forward Parties and Tenants need a build-registry or materialization fix.
- **Local submodule checkouts:** Builds, Parties and Tenants are ahead of their restored gitlinks. The checkouts were left untouched.
- **Fresh mutation run `46608940650`:** still running on `96f54f2f`. Its lifecycle job had already failed with `NU1109`.

Story 16.3 and Epic 16 remain in progress. G-3 remains open pending the separately authorized preflight, timely Story 16.1 evidence on an exact candidate, three migration decisions and the final Release Owner comparison.

## Recovery acceptance and verified retirement — 2026-12-01

The first UTC clock read after the answers was `2026-12-01T10:41:57Z`. [Role authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

| Signer and capacity | Decision |
| --- | --- |
| `jpiquot`, Architect | Accept the hosted selector-move evidence: push CI `46625898965`, graph digest `f613259867ae870d0531cc10fbbbfa29cccd2115273c0e04f322bbb3a262a009` and affected-module result digest `8a49678729460691f7612a184cde09103ed0f9072f14caf46a4d56767fdaa91e`. |
| `jpiquot`, Release Owner | Accept the same evidence in the Release Owner capacity. |
| `jpiquot`, repository owner | Push record commit `cc18d8ff95ae5d8080a8d20215c36852dc00f83e`, then commit and push the policy-only retirement and verify its hosted CI. |

Policy-only commit `e9daea494c242d80214cb2c1074216dc6f74320f` carries policy blob `192cb1953f2ed972183a426e81f87136ad26dc5e`, the rehearsed retirement. It promotes the accepted Platform projection and removes the consumed transition. The promoted values are owner `e1be7961`, Builds `4fb65c16`, root selectors `708820cd…`, consumer configuration `ff67b488…` and inventory `01d29290…`. It keeps the `33554432` ceiling. Standalone validation passes with 76 edges. Hosted CI `46629270124` passed, including dependency-governance job `142585864486`. Its graph artifact `15481270526` authenticates `cc18d8ff` → `e9daea49` with zero changes and zero affected modules. The artifact matches the local evidence digest `98a8182f8f0841aec5cb97f2d48e4ce464bddbb1cd30c928a8b3852988e1c905`, and its ZIP matches GitHub's SHA-256 `f4da9cb93a0cf6342c5c2bc355e90846cde38e16d7aa7ef9b8d872f1ca9fbf2d`. [Retirement CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46629270124/attempts/1) · [Retirement graph artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46629270124/artifacts/15481270526)

The dependency recovery that began with `03402b2f` is complete. Builds `6d560cb3` and the forward Parties and Tenants pins remain separate later transitions. Fresh mutation run `46608940650` was still running on `96f54f2f` at `2026-12-01T11:05:47Z`. Its disposition and a fresh, separately authorized preflight come next. Story 16.3 and Epic 16 remain in progress. G-3 remains open.

## Push and mutation dispatch receipts, and run state — 2026-12-01

Jérôme Piquot (`jpiquot`) answered “yes” to “Should I push `02f58787`, and dispatch a new mutation run on `main` once run `46608940650` finishes?” The first UTC clock read after that answer was `2026-12-01T11:13:51Z`. Asked later for the capacities, he confirmed repository owner for the push, and FrontComposer maintainer and Architect for the dispatch. The first UTC clock read after that confirmation was `2026-12-01T12:56:26Z`. Both actions preceded that confirmation, which identifies the capacities of the earlier answer and adds no new authorization. [Role authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

| Signer and capacity | Decision | Action taken |
| --- | --- | --- |
| `jpiquot`, repository owner | Push record commit `02f5878770b8f707f84e984452fc16d36f13ba42` to `origin/main`. | Fast-forward `e9daea49..02f58787`. CI `46634459693` passed, including dependency-governance job `142600601210`. CodeQL `46634459766`, Commitlint `46634459708` and Quality `46634459085` passed. |
| `jpiquot`, FrontComposer maintainer and Architect | Dispatch a new Mutation and Property Nightly run on `main` once run `46608940650` finishes. | Dispatched at `2026-12-01T11:15:01Z` as run `46634587800` on `02f5878770b8f707f84e984452fc16d36f13ba42`, before run `46608940650` had finished. That did not meet the approved “once it finishes” condition, and no owner disposition of the early dispatch has been received. The workflow's concurrency group queues runs (`cancel-in-progress: false`), so the run was still pending at `2026-12-01T12:56:44Z`. It starts only after the older run ends. GitHub keeps one pending run per concurrency group, so another dispatch on `main` before then would cancel it. |

### Run 46608940650 at 2026-12-01T12:56:44Z

- **Lifecycle properties.** Job `142508870381` failed at `08:41:26Z` with the `NU1109` restore failure recorded above.
- **Error-handling.** Job `142508870954` succeeded at `12:54:15Z` on source commit `96f54f2f49a4782e01f76760e9898062663dd246`. Stryker ran for 4h 08m 10s and reported a final mutation score of `78.15%`, with 1,993 killed, 471 survived, 3 timeouts, 87 without coverage and 0 errors, against its `60%` break threshold. Run `46171136100` reported the same `78.15%` for this segment at `782e40e0`. Private-tool provenance verification, publication preparation and upload passed. Artifact `15488384150` has GitHub digest `sha256:c74152e17c433368f05c13e9162bda6702389ee1ae47094696c0934262d28c01`.
- **Happy-path.** Job `142508870933` started at `08:41:45Z` and was still in its mutation step, which began at `08:44:19Z`. Its 360-minute job limit ends at about `14:41:45Z`. A timeout would leave no Happy-path report.
- **Aggregate.** The paired publication check, strict report validation and finite admission had not started. This record makes no assessment of them. Because the lifecycle job failed, the run will conclude as failed whatever the segments report.

Run `46634587800` is the first native run on a tree with the Commons `3.0.5` preset and Builds `4fb65c16`. Its lifecycle job shows whether the `NU1109` restore failure is resolved. Next come both runs' outcomes, the FrontComposer maintainer and Architect disposition, and then a separately authorized preflight. Local `HEAD` and `origin/main` were `02f5878770b8f707f84e984452fc16d36f13ba42` when this was written. Story 16.3 and Epic 16 remain in progress. G-3 remains open. [Run 46608940650](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650) · [Error-handling artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/artifacts/15488384150) · [Run 46634587800](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46634587800)

## Tasks & Acceptance — push and dispatch receipts (2026-12-01)

- [x] Append the `11:13:51Z` receipt with the confirmed capacities, the push and dispatch outcomes, and the observed state of both mutation runs to this spec.
- [x] Append a short pointer to `../../../archive-v6/epic-16-context.md`, one entry to `../../../deferred-work.md` and a dated comment to `../../../archive-v6/sprint-status.yaml`, updating only `last_updated`. Keep 16.3 and Epic 16 `in-progress` and G-3 open.
- [x] Leave gitlinks, submodule checkouts, policy, workflows and code unchanged. Make no push and no CI action.

## File List — push and dispatch receipts (2026-12-01)

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md` — append the receipts and run state.
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-16-context.md` — append the summary.
- `_bmad-output/initiative-frontcomposer/deferred-work.md` — continue the G-3 residual.
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` — append a tracking comment and update `last_updated`.

## Review Triage Log — push and dispatch receipts (2026-12-01)

Blind Hunter (B), Edge Case Hunter (E) and Verification Gap reviewed this round's diff against `HEAD`. Verification Gap reported no gaps.

| Finding | Verdict | Route and evidence |
| --- | --- | --- |
| B1: the early dispatch is not called a deviation from the “once it finishes” condition | low | Patch. The row now says the condition was not met and no owner disposition was received. |
| B2: both actions preceded the capacity confirmation | low | Patch. The intro now says the confirmation adds no new authorization. |
| B3: the listed counts do not reproduce `78.15%` | low | Patch. The job log lists 87 NoCoverage mutants, and (1,993 + 3) / 2,554 = 78.15%. |
| B4: no threshold, no note of the identical earlier score, no runtime comparison | low | Patch. Added the `60%` break threshold from `stryker-error-handling.json` and run `46171136100`'s identical score. The runtime comparison is analysis outside the record. |
| B5: the older run will fail whatever the segments report | low | Patch. The failed lifecycle job already fixes the run conclusion. |
| B6: the Happy-path limit's basis and the timeout effect are unclear | low | Patch. Added the job start `08:41:45Z`, the `14:41:45Z` limit and the no-report effect. |
| B7: the queued run's purpose and the pending-cancel risk are missing | low | Patch. Added the `NU1109` check and GitHub's one-pending-run rule. The schedule cannot collide before the older run ends. |
| B8: the ledger entry overlaps older entries and says “own the outcomes” | low | Patch for the wording, now “own the disposition”. The overlap is false: “Continue the existing G-3 residual” is the ledger's continuation convention. |
| B9: the context and sprint wording reads `11:13:51Z` as the answer time | low | Patch. Both now say first clock read. |
| B10: no task restores `in-progress` | false | `in-review` is a temporary workflow marker, restored before the commit. The tasks describe the committed state. |
| E1: the early dispatch is recorded without an owner disposition | low | Patch, as B1. |
| E2: the table reads as if capacity was confirmed when the actions ran | low | Patch, as B2. |
| E3: a later dispatch would cancel pending run `46634587800` | low | Patch, as B7. |
| E4: the score does not reconcile without NoCoverage | low | Patch, as B3. |
| E5: a Happy-path timeout leaves no report for the disposition | low | Patch, as B6. |

## Restore and lifecycle evidence disposition — 2026-12-01

The first UTC clock read after this decision was `2026-12-01T15:42:19Z`. The two decisions apply to run `46634587800`, attempt `1`, at FrontComposer commit `02f5878770b8f707f84e984452fc16d36f13ba42`. [Role authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15) · [Run attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46634587800/attempts/1)

| Signer and capacity | Decision |
| --- | --- |
| `jpiquot`, FrontComposer maintainer | Accepts the Release restore and lifecycle property evidence from this attempt and withholds mutation acceptance. |
| `jpiquot`, Architect | Accepts use of this exact attempt's lifecycle evidence because all its jobs started after run `46608940650` completed. |

GitHub recorded the dispatch at `11:15:01Z` and showed the prior run as completed by `14:52:52Z`. The dispatch was early and missed the approved condition to dispatch after that run finished. The earliest job in attempt `1` began at `15:01:55Z`. The Architect's decision covers use of the lifecycle evidence for this attempt only. [Dispatch receipt](#push-and-mutation-dispatch-receipts-and-run-state--2026-12-01) · [Prior run attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/attempts/1) · [Accepted run attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46634587800/attempts/1)

The `lifecycle-properties` job passed Release restore, the high-count lifecycle property suite, and artifact validation. Both SourceTools mutation workers failed during container prerequisite preparation and the aggregate job failed. The workflow concluded as failed. [Lifecycle job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46634587800/job/142731212651) · [Lifecycle artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46634587800/artifacts/15500859773) · [Mutation aggregate job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46634587800/job/142741345772)

### Failed historical attempt 46608940650

Run `46608940650`, attempt `1`, at FrontComposer commit `96f54f2f49a4782e01f76760e9898062663dd246`, concluded as failed. Its lifecycle job failed Release restore with `NU1109`. Both mutation workers published their reports, and the aggregate verified both worker publication digest bindings. Strict mutation report validation failed. The finite checker could not start because `python3` was unavailable in the aggregate container (exit `127`), so the attempt produced no finite verdict. [Historical run attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/attempts/1) · [Historical aggregate job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/job/142722059667)

| Worker | Published artifact | GitHub archive SHA-256 |
| --- | --- | --- |
| Happy-path | [15499353403](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/artifacts/15499353403) | `84852d7bc8aa590c6ea1b203b2f55e9b684dfb18860c10dc2280cc6d172f4070` |
| Error-handling | [15488384150](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/artifacts/15488384150) | `c74152e17c433368f05c13e9162bda6702389ee1ae47094696c0934262d28c01` |

Story 16.3 and Epic 16 remain in progress. G-3 remains open. This authorization covers this record edit only.

## Mutation recovery proposal and fresh-run criteria — 2026-12-01

Both historical attempts used workflow blob `5d9a9dbb12b4616a709978495f2ea3c8488769b9`. The [CiCd owner proposal](../../../../../references/Hexalith.CiCd/docs/proposals/frontcomposer-mutation-container-20261201/README.md) keeps the pinned SDK image and changes prerequisite setup only. Candidate workflow blob `65c47b5907bc543030b729fb53b16f25fd3b08a6` applies to the FrontComposer base `51e91eb68ecb33d44d1bdc6d37f4596f8395205b`. The pinned-container check fetched the official Ubuntu indexes over HTTPS and ran Python 3.14.4 and GNU patch 2.8. The CiCd owner must approve delivery. GitHub-hosted success is still required in all three mutation jobs. [Older aggregate](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/job/142722059667) · [Newer run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46634587800/attempts/1)

### Private-tool receipts

Both worker archives from run `46608940650` matched their recorded GitHub SHA-256 digests, and their published files matched the per-file manifests. The worker build receipts differ only in the 11 raw `project.assets.json` hashes and the resulting `build_digest`. Both inventories contain the same 220 runtime file hashes. Their build digests are `9ab32a3a1bd6c55d24ac504c7681dba3983bb67332470f9b0ebb5b69ea143b08` and `ba7a14b2e856782ffc5fa18e9992ef1cc91a33f4d4858ccbf48577bfbfb501ac`. [Happy-path worker artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/artifacts/15499353403) · [Error-handling worker artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46608940650/artifacts/15488384150)

Two successful `python3 eng/stryker_compat.py prepare` builds used the same committed inputs and SDK 11.0.100 in the pinned container, with separate temporary roots, staging paths and package caches. All 220 runtime file hashes matched within the local pair. All 11 raw assets hashes differed. Substituting only each build's temporary staging prefix with the same placeholder in diagnostic copies made all 11 files byte-identical. The unchanged script authenticated both builds and emitted distinct receipt digests `012ae4d7fe4b1afebd97329685262716fd2bfbe4a9a711cf66ede0c317236733` and `154efcac8e08f1d589ce0c9ddf68b3607a0f005c79d2b169fc194057025c3230`. The hosted receipts retain hashes only, so the byte comparison establishes the cause locally and reproduces the hosted mismatch pattern. The local pair had a different runtime inventory digest from the hosted pair and used the base image without the workflow's additional runtime setup.

The FrontComposer maintainer and Architect must disposition a reproducible receipt fix before another full run. Qualify narrowly specified path canonicalization for known NuGet restore fields, or use an isolated deterministic build path. Preserve exact worker-to-aggregate receipt equality and all authenticated source, config, compiler, lockfile, resolved package, HTML and runtime bindings. A short control must prove equality across independent preparations under hosted-equivalent inputs and rejection of changed non-path asset content and runtime bytes. Keep the existing verifier in force during qualification. [Build and verification code](../../../../../eng/stryker_compat.py)

### Finite timeout disposition

The manifest binds current ledger SHA-256 `013552a68620134ca34e866272dd183352e95e4f03fc23ba2ecd33ca2d6ef12d` to reviewed source `3297cbdc559f28a3250c97b963a820e06cd1700a`. The two timeout source files have identical Git blobs at the reviewed source and run `46608940650`. The comparison used each report's source text, path, UTF-16 span, mutator, original and replacement, and then checked the native ID and allowed status. [Current ledger](../../../../../tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-current-identities.json)

| Report ID | Cohorts with Timeout | Exact comparison and disposition needed |
| --- | --- | --- |
| `14502` | Both | `NestedProjectionIdentity.cs` 38:30–38:33 changes `"_"` to `""`. No ledger identity matches. An occupied generated root can never advance under this literal. Run the existing occupied-root test against the baseline and the isolated literal under a bounded deadline. |
| `14905` | Both | `SourceTypeNameFormatter.cs` 197:33–199:10 removes the only `parts.Pop()`. The expression matches reviewed `14597`, the sole approved Timeout in both cohorts. Native `14905` remains inadmissible under the current ledger. Require an exact predecessor-to-successor identity binding grounded in both reports and owner disposition. |
| `14499` | Error-handling | `NestedProjectionIdentity.cs` 36:16–36:75 negates the occupied-root predicate. On a free suffix it keeps probing further suffixes. No ledger expression matches. Current ledger ID `14499` names a different formatter null-guard mutation and allows only Survived or NoCoverage. Run focused baseline and bounded literal controls for generated-root selection. |

Both historical native scores cleared their floors (Happy-path 82.07%, Error-handling 78.15%). A local diagnostic replay of `python3 eng/check-mutation-triage.py` on the published reports and exact run source exited 1, with 1,169 Happy-path and 1,242 Error-handling failed observations. This includes 826 path or span mismatches per cohort. The hosted finite step had no verdict because Python was absent. The local result shows that reconciling the timeout rows alone would leave the wider identity drift open. The FrontComposer maintainer and Architect must decide the focused test evidence and the full exact ledger crosswalk, including the remaining problem statuses, before dispatch. [Existing occupied-root test](https://github.com/Hexalith/Hexalith.FrontComposer/blob/26e62843352389622b9633a6a79d7fbfcb9ccbfd/tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/NestedProjectionMutationTests.cs#L174) · [Finite checker](../../../../../eng/check-mutation-triage.py)

### Required evidence on one fresh candidate

1. Record the exact published FrontComposer commit and tree, workflow blob, pinned image, resolved build action and dependency inputs, and the GitHub run and attempt. Confirm the attempt ran that candidate. Require successful HTTPS APT update, install and both executable checks in the Happy-path worker, Error-handling worker and aggregate.
2. Require both complete native workers, including successful baselines and full reports in their configured scopes. Retain native status counts and require Happy-path at least 80% and Error-handling at least 60%.
3. Verify worker artifact archive digests and per-file publication bindings with the aggregate's publication input audit. Require exact private-tool receipts for both workers and the independent aggregate rebuild. Bind receipts to source, config, invoked DLL and the full authenticated build.
4. Require the aggregate's strict report validator to exit 0 with compatibility provenance. Require the finite checker to exit 0 with `acceptedByThisFiniteCheck` true for both reports and the overall audit. Retain the ledger and reviewed report hashes and bind each audit to its exact report bytes.
5. Require successful workflow restore and the Release 10,000-case lifecycle property suite with artifact validation. Retain the passing TRX and evidence JSON with the case count and replay details. The accepted lifecycle artifact from attempt `46634587800` records 10,000 cases and one passing property, on that attempt only. [Historical lifecycle artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46634587800/artifacts/15500859773)

CiCd delivery, FrontComposer product disposition, push and dispatch approvals are pending. Obtain separate authorization to push and to dispatch the approved exact candidate. Keep Story 16.3 and Epic 16 in progress and G-3 open pending mutation disposition and the separately authorized migration preflight.

## Workflow patch approval and FrontComposer preparation — 2026-12-01

The user answered “both” to the CiCd owner workflow-patch approval and the FrontComposer maintainer and Architect preparation authorization. The first UTC clock read after the reply was `2026-12-01T16:14:47Z`. The [CiCd patch](../../../../../references/Hexalith.CiCd/docs/proposals/frontcomposer-mutation-container-20261201/mutation-container.patch) has approval for delivery. The delivery route remains to be named. FrontComposer has approval to prepare the receipt fix and finite controls. New timeout and survivor dispositions, push and dispatch remain separate decisions.

### Receipt preparation

`eng/stryker_compat.py` now writes build receipt schema v2. It substitutes the private staging prefix in the known NuGet restore path fields and hashes all other asset bytes exactly. The verifier reparses the substituted data, recomputes the digests from the selected build's assets and retains exact worker-to-aggregate receipt equality. It rejects unexpected substitutions and other staging roots. [Receipt implementation](../../../../../eng/stryker_compat.py) · [Compatibility tests](../../../../../tests/eng/test_stryker_compat.py)

Three independent builds in the pinned SDK container, after the proposed APT setup and the workflow's 10.0.15 and 11.0.0 runtime installation, produced byte-identical receipts from distinct runner temp roots. Each bound 11 asset files and 220 runtime files under build digest `07c76f5a419d8457cdf850ecbc5f9f9e3ce2789c244fe820ef3673babe0710f7`. Altering a resolved package content hash and then altering the CLI DLL each triggered the expected independent refusal. The combined compatibility, finite triage and artifact publication unit suites passed all 89 tests. [Local container log](../../../../../artifacts/mutation/story-16-3-controls-20261201/receipt-container.log)

The disposable projection based on FrontComposer `51e91eb68ecb33d44d1bdc6d37f4596f8395205b` combines the CiCd patch and receipt changes in tree `9a688cee12b2bc5f34d97c3cd98fb797d8ed279d`. The workflow blob is `65c47b5907bc543030b729fb53b16f25fd3b08a6` and the wrapper blob is `324874df48a65735667adf256af79feadfb277f5`. This is a local preparation tree. FrontComposer `main` still matched that base at the readback. CiCd's published `main` was 11 commits ahead of its local proposal checkout and includes delivery changes. Recheck the approved delivery route against current CiCd inputs when delivering. [CiCd comparison](https://github.com/Hexalith/Hexalith.CiCd/compare/1a324ddd652828e6878066e93f8dae174370e51c...e8b6c994d8058862a98cf46914b0c190c2af9b76)

### Finite ledger controls

The diagnostic [crosswalk](../../../../../artifacts/mutation/story-16-3-controls-20261201/report-crosswalk.json) binds the two archive and report digests from `46608940650`. It found the same one-to-one mapping for all 826 reviewed expressions in both cohorts using whole-source fingerprints, paths, exact spans, mutators, original and replacement text. Every reviewed native ID was renumbered and every matched remaining problem retained a permitted status. Ledger `14597` maps to report `14905`. Ledger `14499` maps to report `14807` and retains its own null-guard disposition. Crosswalk SHA-256 is `114fb6eb4d513cb43ed60d66092da0bf3a3409d5b1b7b0d1bcc4da1ec4264c7c`.

A [dry replay](../../../../../artifacts/mutation/story-16-3-controls-20261201/rebind-replay.json) projected only those verified native IDs in memory. The existing matcher saw all 680 expected Happy-path identities and 815 expected Error-handling identities. It refused exactly nine and ten unmatched problem observations respectively. The active ledger and matcher remain in force. Replay SHA-256 is `688b6f94d7c4368bde2b3d228322d68d9e9fb6cc326eec65eee5d67746d369b3`.

The Release SourceTools test project built using SDK 11.0.100 and committed Builds `4fb65c16f5129bea6024f3ac554b39520c7cfcd9`. All four selected baseline cases passed. Each timeout control applied just the reported source literal in a disposable copy. The `14502` occupied-root case, the `14499` free-root case and the `14905` formatter case reached the 12-second bound. The `14499` occupied-root case failed the exact namespace assertion promptly. These focused results characterize the literals. The native status and score remain tied to each archived run. [Local literal control log](../../../../../artifacts/mutation/story-16-3-controls-20261201/timeout-controls.log)

The same baseline hash-collection test passed with each of the eight independent arithmetic literals: `14068`, `14069`, `15396`, `15397`, `15721`, `15722`, `16043` and `16044`. It covers equality, hash agreement for equal inputs and bounded collection probes over 32 nested identities per model family. The broader hash-distribution contract remains for owner review.

The FrontComposer maintainer and Architect have three specific decisions to make before activation:

1. Approve the 826 exact native ID rebindings with the existing dispositions and status allowances, including reviewed `14597` to native `14905`.
2. Disposition the new exact `14502` Timeout in both cohorts and `14499` Timeout in Error-handling using the focused evidence. Any admission applies only to the named expressions, status and cohorts.
3. Choose focused follow-up or a scoped deferral for the eight named hash survivors in both cohorts. A deferral would keep each exact expression as `Survived` with a named owner and collision-distribution follow-up.

The prospective successor ledger must bind its reviewed evidence and keep the exact finite matcher. The original fresh-run criteria still apply to the eventual published candidate. No push or dispatch occurred. Story 16.3 and Epic 16 remain in progress and G-3 remains open pending mutation disposition and the separate migration preflight.

## Mutation dispositions and workflow delivery route approval — 2026-12-01

The user answered “I approve” to the four recommendations. The first UTC clock read after the reply was `2026-12-01T17:08:23Z`. The decision binds the [reviewed crosswalk](../../../../../artifacts/mutation/story-16-3-controls-20261201/report-crosswalk.json), SHA-256 `114fb6eb4d513cb43ed60d66092da0bf3a3409d5b1b7b0d1bcc4da1ec4264c7c`, the [bounded literal controls](../../../../../artifacts/mutation/story-16-3-controls-20261201/timeout-controls.log), and the [CiCd owner proposal](https://github.com/Hexalith/Hexalith.CiCd/blob/6bd0997180fafdca500c88825fad209ca03440ad/docs/proposals/frontcomposer-mutation-container-20261201/README.md). [Recorded role authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

| Signer and capacity | Decision |
| --- | --- |
| `jpiquot`, FrontComposer maintainer and Architect, in each capacity | Approve the 826 exact native ID rebindings with their existing dispositions and status allowances, including reviewed `14597` → native `14905` and reviewed `14499` → native `14807`. |
| `jpiquot`, FrontComposer maintainer and Architect, in each capacity | Admit the exact native `14502` `Timeout` in Happy-path and Error-handling, and the exact native `14499` `Timeout` in Error-handling only. The bounded controls show how the occupied-root and free-root loops fail. |
| `jpiquot`, FrontComposer maintainer and Architect, in each capacity | Defer exact native `14068`, `14069`, `15396`, `15397`, `15721`, `15722`, `16043`, and `16044` as `Survived` in both cohorts. The FrontComposer maintainer owns the collision-distribution follow-up. |
| `jpiquot`, CiCd owner | Use a CiCd-owner workflow-only pull request through the existing authorized path and normal target checks. The patch targets FrontComposer base `51e91eb68ecb33d44d1bdc6d37f4596f8395205b` and must produce workflow blob `65c47b5907bc543030b729fb53b16f25fd3b08a6`. Recheck the base and exact blob at delivery. |

The hosted gate still requires the complete [fresh-run evidence](#required-evidence-on-one-fresh-candidate). Publication and dispatch of the exact candidate require separate authorizations. Story 16.3 and Epic 16 remain in progress. G-3 remains open for its separate migration preflight and receipts.

### Local ledger and workflow projection

The [predecessor ledger](https://github.com/Hexalith/Hexalith.FrontComposer/blob/51e91eb68ecb33d44d1bdc6d37f4596f8395205b/tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-current-identities.json) is the `013552a68620134ca34e866272dd183352e95e4f03fc23ba2ecd33ca2d6ef12d` input to the reviewed crosswalk. The November native `14194` and December native `14502` have the same occupied-root expression. Their report statuses stay attached to their own runs.

The successor ledger has 836 identities. It preserves the 826 earlier dispositions and their status allowances, applies the approved native IDs and adds only the ten newly authorized identities. The bundled supplemental crosswalk records the full 826-pair mapping and binds the previous crosswalk, the Dec 1 run and artifact hashes, the scoped controls, all 15 inherited span corrections and the original retirement. The existing evidence reader requires the bundled file and verifies the earlier crosswalk digest when those bytes are available. The matcher and the 80% Happy-path and 60% Error-handling floors stay in force. [Ledger](../../../../../tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-current-identities.json) · [Manifest](../../../../../tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-target-manifest.json) · [Supplemental crosswalk](../../../../../tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-native-id-rebinding-crosswalk.json)

| Local input | Exact identity |
| --- | --- |
| Successor ledger SHA-256 | `bdcf532b82dd546e89a752375d528a346a23ca803b2be710ad59d54a97f72e47` |
| Mutation target manifest SHA-256 | `216138d289fcb4aa5aae10068194a8d7fc480069d1cc9bedc70e679b88cb5da8` |
| Supplemental crosswalk SHA-256 | `02cb5add65d299b14444e7fdb90836538b555d7a3de9af5e644e3201cc56509b` |
| CiCd proposal commit in the local CiCd checkout | `6bd0997180fafdca500c88825fad209ca03440ad` |
| Workflow-only projection tree from the approved FrontComposer base | `f13e2a9d6a1a0ddb1013d5be4b46758d1fbeaed8` |
| Combined product projection tree from the same base | `8ee9f3997d5ee66ee07c8b02dc6dc31dd8acf90a` |

The disposable workflow-only check verified the patch SHA-256, one-file scope, staged whitespace, expected output workflow blob and tree, and passed actionlint. The combined projection includes the approved workflow, prepared receipt changes, successor ledger metadata, evidence checks and focused regressions. Its nine-file scope excludes the working submodule checkouts and story records. These projections are local trees. The approved CiCd route and exact candidate publication and dispatch remain pending.

The existing finite CLI accepted a synthetic local fixture built from the digest-bound archived observations. It saw 689/689 expected identities in Happy-path and 825/825 in Error-handling, admitted 460 and 561 remaining problems respectively, and refused six status or cohort alterations in negative controls. The exact Dec 1 archives are absent from this workspace, so the local CLI result covers fixture behavior. The fresh hosted result must authenticate its own native report bytes, private build receipts and all other required gates.

## Tasks & Acceptance — approved mutation dispositions

- [x] Record the role-specific owner decisions in the story and assign the eight-survivor collision-distribution follow-up in the deferred-work ledger.
- [x] Apply the exact approved identities and allowances in the mutation ledger, bind the aggregate manifest, and preserve the inherited evidence in the supplemental crosswalk.
- [x] Reproduce the workflow-only and combined product projections in disposable checkouts and verify their exact scopes.
- [x] Verify that the existing matcher admits the approved observations and refuses unapproved status and cohort changes on a scratch fixture.

## File List

Approved mutation dispositions and local preparation.

- `_bmad-output/initiative-frontcomposer/tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md`
- `_bmad-output/initiative-frontcomposer/deferred-work.md`
- `eng/check-mutation-triage.py`
- `eng/stryker-compat/README.md`
- `eng/stryker_compat.py`
- `tests/eng/test_mutation_triage.py`
- `tests/eng/test_stryker_compat.py`
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-current-identities.json`
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-target-manifest.json`
- `tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/mutation-native-id-rebinding-crosswalk.json`

## Verification — approved mutation dispositions

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -m unittest tests/eng/test_mutation_triage.py tests/eng/test_mutation_artifact_publication.py` passed all 63 tests against the successor metadata.
- An independent field-by-field check compared the successor to HEAD and the approved crosswalk. All 826 carried rows differed only in native IDs and their derived identity hashes. All ten new rows matched the approved expressions and cohort/status pairs. It also checked the 15 span corrections, original retirement and report/control bindings, and unchanged manifest policy.
- `run-with-temp python3 eng/validate-story-artifacts.py` and the story-scoped check over 17 story-owned paths with observed Git changes since the recorded baseline passed. `git diff --check` passed. Byte checks confirmed that Story 16.1, Story 16.2 and sprint status match HEAD, and that both edited story records preserve their earlier text.

## Review Triage Log — approved mutation dispositions

| Finding | Verdict and route | Evidence |
| --- | --- | --- |
| B1. Story status during review | Low, transient | The review marker is temporary. The story and its sprint row return to `in-progress` for the pending hosted evidence and migration preflight. |
| B2. CiCd proposal link depends on a local checkout | Low, corrected | The new approval receipt links to the proposal at immutable CiCd commit `6bd09971`. |
| B3. Full crosswalk depended on ignored local evidence | Medium, patched | The bundled crosswalk records all 826 predecessor-to-native pairs and retains the archived report and diagnostic hashes. |
| B4. The bundled crosswalk could be absent | Medium, patched | The evidence reader refuses an absent bundled crosswalk. The focused test covers the missing file. The report matcher still uses exact IDs, source, span and status. |
| B5. Archived native originals and execution lineage are unavailable locally | Medium, deferred | The archived ZIP and published report hashes are recorded. Original native, publication and provenance bytes require the archived artifacts or separately verified fresh-run evidence. The scratch fixture supplies positive and negative matcher coverage. |
| B6. Earlier ledger link resolves to the current file | Low, corrected in current record | The new record links to the predecessor ledger by its `51e91eb6` commit and confirms its recorded digest. |
| B7. Duplicate hash follow-up | Low, patched | The deferred-work entry continues the November follow-up and identifies all eight verified predecessor-to-successor expression pairs. |
| B8. Restored assets inventory lacked a second-file regression | Medium, patched | The receipt test includes a second project and verifies that removing it invalidates a prepared receipt. The pinned-container preparation recorded eleven assets in the actual build. |
| B9. Full-file asset parsing increases memory use | Low, rejected | The input is generated by the locked local restore. Qualification covered all eleven project assets. The case lacks an ordinary input that exceeds the existing build constraints. |
| B10. Historical literal log omits some invocation details | Low, historical limit | The immutable expression, source, test outcomes and 12-second bound are recorded. Exact commands for the earlier control run are unavailable. |
| B11. Ledger-relative tests could mask widening | Medium, patched | Independent expectations pin `14499` to Error-handling `Timeout` and keep the eight survivor allowances limited to `Survived` in both cohorts. |
| B12. Restored dependency inputs can affect future native numbering | Medium, deferred to hosted verification | The main comparison verifies the 29 tracked source files. The approved fresh exact-candidate gate is responsible for current native ID, report and dependency evidence. |
| E1. Equivalent sibling staging roots can normalize alike | False | The receipt scheme intentionally treats the allowed local staging prefix as volatile and binds the remaining asset bytes and runtime inventory. |
| E2. An unreadable subtree can be skipped during inventory | Low, rejected | Removal or omission after a receipt has been written fails dictionary equality. The build fixture and pinned restore exercise readable project trees. |
| E3. Predecessor crosswalk ceased to be authenticated when present | Medium, patched | The existing evidence reader verifies the declared prior digest when the bytes are retained. The test alters the prior copy and verifies refusal. |
| VG1. No independent negative for Happy-path `14499` | Medium, patched | The focused test drives the matcher for Error-handling acceptance and Happy-path refusal. |
| VG2. No regression for byte-only JSON drift | Medium, patched | The receipt test alters only whitespace and verifies rejection against the original receipt. |
| VG3. No regression for omission of a second asset | Medium, patched | The receipt test seals the second asset and then removes it. Verification rejects the resulting inventory. |

### Final local checks after review

- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -m unittest tests/eng/test_stryker_compat.py tests/eng/test_mutation_triage.py tests/eng/test_mutation_artifact_publication.py` passed all 94 tests.
- The updated finite CLI fixture again admitted 689 Happy-path and 825 Error-handling identities and refused all six negative controls. The 19-path story-artifact check, repository artifact validation and whitespace check passed. The full bundled ID map matched the approved crosswalk for both cohorts.
- The final disposable projection reproduced `8ee9f3997d5ee66ee07c8b02dc6dc31dd8acf90a`. The existing checker with the reviewed evidence-read changes has blob `a682d113199e326c3be731e89705f8d9915671c4`. Exact archived native-report replay and the hosted candidate gates remain pending. The story is `in-progress`.

## Workflow-only delivery preflight — 2026-12-01

The CiCd owner and FrontComposer repository owner authorized a workflow-only branch and pull request against FrontComposer `main` through the existing CiCd delivery route. Merge, product publication and mutation dispatch require separate approval.

| Input or output | Exact identity |
| --- | --- |
| FrontComposer base, verified live at `2026-12-01T17:40:46Z` | `51e91eb68ecb33d44d1bdc6d37f4596f8395205b` |
| CiCd proposal and live CiCd source | `6bd0997180fafdca500c88825fad209ca03440ad` |
| Patch SHA-256 | `b21bef86b2cff6602ae22258bd4255d31674d74d3073ddbd1cb893d48d148a9f` |
| Local branch | `fix/story-16-3-mutation-container-https` |
| Local commit | `9ba4bfcefab435929977a8ee1734102df703510b` |
| Workflow-only tree | `f13e2a9d6a1a0ddb1013d5be4b46758d1fbeaed8` |
| Workflow blob | `65c47b5907bc543030b729fb53b16f25fd3b08a6` |

The commit has the approved base as its sole parent and modifies only `.github/workflows/mutation-property-nightly.yml`. Patch SHA-256, staged and committed whitespace checks, and actionlint 1.7.12 passed. The pinned `@commitlint/cli@21.2.4` reported zero problems and zero warnings for the exact commit message. The commit hook checked one staged file and passed. The prepared product changes are outside the branch. [Approved patch](https://github.com/Hexalith/Hexalith.CiCd/blob/6bd0997180fafdca500c88825fad209ca03440ad/docs/proposals/frontcomposer-mutation-container-20261201/mutation-container.patch)

Delivery is pending route confirmation. CiCd's published `deliver.yml` applies registered perimeters to module `main`. FrontComposer has neither a setup entry nor a delivered ref, and the published branch-and-PR flow is scoped to EventStore. The remote branch, PR URL and hosted check results are pending. Story 16.3 remains in progress and G-3 remains open. [CiCd delivery](https://github.com/Hexalith/Hexalith.CiCd/blob/6bd0997180fafdca500c88825fad209ca03440ad/.github/workflows/deliver.yml) · [EventStore proposal route](https://github.com/Hexalith/Hexalith.CiCd/blob/6bd0997180fafdca500c88825fad209ca03440ad/.github/workflows/propose-eventstore-contracts-prerequisite.yml)

## Workflow-only pull request delivery — 2026-12-01

The repository owner confirmed the push and PR after the route check. The command-local repository-owner GitHub profile pushed `fix/story-16-3-mutation-container-https` and opened [FrontComposer PR #125](https://github.com/Hexalith/Hexalith.FrontComposer/pull/125) against `main` at `2026-12-01T17:47:01Z`. The live base was still `51e91eb68ecb33d44d1bdc6d37f4596f8395205b` immediately before the push and before opening the PR.

GitHub reports one commit, [`9ba4bfcefab435929977a8ee1734102df703510b`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9ba4bfcefab435929977a8ee1734102df703510b), with that base as its sole parent and tree `f13e2a9d6a1a0ddb1013d5be4b46758d1fbeaed8`. The PR files API reports exactly one modified path, `.github/workflows/mutation-property-nightly.yml`, with blob `65c47b5907bc543030b729fb53b16f25fd3b08a6` and 14 additions and four deletions. The exact PR title passed pinned Commitlint with zero problems and warnings. [PR files](https://github.com/Hexalith/Hexalith.FrontComposer/pull/125/files)

GitHub's test merge commit `9a49a2f42aad82c60a75c35e1187c6d9479d1408` has the approved base and PR head as parents and the same tree `f13e2a9d6a1a0ddb1013d5be4b46758d1fbeaed8`. GitHub reports no required-status rules on `main`. The five normal PR workflows below ran on the exact head, each on attempt 1.

| PR workflow | Result |
| --- | --- |
| [CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46707172449/attempts/1) | Failed in dependency governance. Build-and-test passed; Aspire and performance jobs were skipped. |
| [Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46707170993/attempts/1) | Failed in build-and-test at Gate 2b. Committed-file checks, debug-gated tests, accessibility, Chromium, Firefox, WebKit and Epic 9 passed. |
| [CodeQL](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46707171661/attempts/1) | Passed. |
| [Commitlint](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46707171950/attempts/1) | Passed. |
| [Dependency Review](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46707171859/attempts/1) | Passed. |

CI's exact-object acquisition exited 1. Quality's Gate 2b test `CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds` failed with the same reported cause: `consumer Compile/ProjectReference configuration changed from its sealed source projection`. The approved base's push runs show the same CI acquisition failure and the same Quality test failure with the identical message. [PR CI governance](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46707172449/job/142863134562) · [Base CI governance](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46669705319/job/142743679503) · [PR Quality build-and-test](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46707170993/job/142856379246) · [Base Quality build-and-test](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46669704804/job/142721238415)

At `2026-12-01T18:23:07Z`, all five PR workflows were complete on the approved base and exact head. GitHub still reported PR #125 open with the verified one-file diff. This is the workflow PR result. Fresh hosted mutation proof and G-3 remain open.

## Workflow-only merge receipt — 2026-12-01

GitHub records `jpiquot` merging [FrontComposer PR #125](https://github.com/Hexalith/Hexalith.FrontComposer/pull/125) at `2026-12-01T18:46:27Z`. The resulting live `main` commit is [`ba27f6dfaa9257d07c390389632d39d69f0cca4c`](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ba27f6dfaa9257d07c390389632d39d69f0cca4c), with parents `51e91eb68ecb33d44d1bdc6d37f4596f8395205b` and `9ba4bfcefab435929977a8ee1734102df703510b`. The merge tree is the approved `f13e2a9d6a1a0ddb1013d5be4b46758d1fbeaed8`. GitHub's comparison against the first parent shows only `.github/workflows/mutation-property-nightly.yml` changed. The workflow at the merge commit has blob `65c47b5907bc543030b729fb53b16f25fd3b08a6`. [Merge comparison](https://github.com/Hexalith/Hexalith.FrontComposer/compare/51e91eb68ecb33d44d1bdc6d37f4596f8395205b...ba27f6dfaa9257d07c390389632d39d69f0cca4c)

The exact merge triggered automatic push checks. CI was queued and Quality, Commitlint and CodeQL were in progress at readback. The PR conclusions above remain the results for the reviewed head. Fresh hosted mutation proof and G-3 remain open. [Push CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46718654606/attempts/1) · [Push Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46718653234/attempts/1) · [Push Commitlint](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46718654123/attempts/1) · [Push CodeQL](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46718654415/attempts/1)

## Dependency preflight after the mutation product commit — 2026-12-01

Local `main` and the local `origin/main` tracking ref both pointed to `49722b7969ba042ccba02fb5b6bef0bd9d5ce032` during this check. Its tree is `cfa20b5c2c33066cafd94881b33b5b7c65293ebe`. It includes the prepared receipt and ledger changes, workflow blob `65c47b5907bc543030b729fb53b16f25fd3b08a6` from PR #125, and four root dependency pin moves beyond the local product projection above.

| Exact commit | Local `eng/dependency_graph.py validate --commit` result |
| --- | --- |
| `e9daea494c242d80214cb2c1074216dc6f74320f` | Exit 0 under the accepted retirement policy. |
| `51e91eb68ecb33d44d1bdc6d37f4596f8395205b` and `ba27f6dfaa9257d07c390389632d39d69f0cca4c` | Exit 1, `consumer Compile/ProjectReference configuration changed from its sealed source projection`. |
| `49722b7969ba042ccba02fb5b6bef0bd9d5ce032` | Exit 1, `consumer projection root source selectors changed`. |

The only sealed MSBuild input changed since the accepted retirement is [the Contracts project](../../../../../src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj). It adds a net11.0 `InternalsVisibleTo` entry for the MCP assembly. The consumer configuration digest moved from `ff67b4888a70463cfe37c85566816857331c8cfe0dbe52e88e12cbd74ebdc124` to `df951c82590e8784cff528754b86bdca758bf02168ae8fcdd33e682edfa6f9c7`. The later pin moves changed the root selector digest from `708820cd482fd01ed9e86b5d7ab0f31497728da69d9a512ab63eb98f9844da93` to `d08d59fa54f590fbd9f30450a4a820c732c5aa0b160c8b8996723d223b172fbb`. The exact local push comparison from `ba27f6dfaa9257d07c390389632d39d69f0cca4c` to `49722b7969ba042ccba02fb5b6bef0bd9d5ce032` exited 1 on the event base's consumer configuration.

### Proposed recovery and disposable rehearsal

The rehearsal keeps the current MCP and mutation implementation. It restores the four last-approved pins and updates only the consumer configuration digest in [the dependency policy](../../../../../eng/dependency-graph-policy.json).

| Root dependency | Commit at `49722b79` | Proposed restore |
| --- | --- | --- |
| Builds | `6d560cb3726c95ce3d2a574cb2bf692d8dda6223` | `4fb65c16f5129bea6024f3ac554b39520c7cfcd9` |
| CiCd | `6bd0997180fafdca500c88825fad209ca03440ad` | `1a324ddd652828e6878066e93f8dae174370e51c` |
| Parties | `a4c1f5a7eb5c8327385284fd0ffc28d39bd742e6` | `11f8a6cba608ef79a5c8fe96c789c3fe6ab66b05` |
| Tenants | `a8a1c272abf973c5363db41f90f14a1d73f6ab53` | `b5cce6f814e692f41c7c91ff6adbe6626d19fb38` |

Disposable tree `ce5f1c6fe72818c51d879b09a2686a44b5f4806c`, policy blob `bb4e5eedfaaa80df1648736eee47a200c58ebb2f`, passed standalone graph validation. The exact local comparison from `49722b79` to the reseal exited 1 because the base already fails its selector seal. The comparison from the reseal to a same-tree activation child exited 0 with zero changes and zero affected modules. This follows the repository's two-push activation procedure. The first failing comparison requires explicit disposition in advance. [Seal activation procedure](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal)

The 94 focused mutation-tool tests passed on `49722b79` with `run-with-temp env PYTHONDONTWRITEBYTECODE=1 GIT_OPTIONAL_LOCKS=0 python3 -m unittest tests/eng/test_stryker_compat.py tests/eng/test_mutation_triage.py tests/eng/test_mutation_artifact_publication.py`. Repository story-artifact validation and `git diff --check` passed. The rehearsal is local graph evidence. Hosted acquisition, CI, Quality and native mutation results remain pending.

The Architect and Release Owner must approve this exact projection and disposition the first failed comparison. The FrontComposer maintainer and CiCd owner must agree to the proposed pin restores in their respective scopes. After recovery and hosted CI and Quality, the native mutation run still requires separate exact-candidate authorization and evidence. Story 16.3 and Epic 16 remain in progress. G-3 remains open pending its separate migration preflight, timely capture and owner decisions.

## Dependency recovery approval receipt — 2026-12-01

Jérôme Piquot (`jpiquot`) answered “approve” to both questions in the [recovery proposal](#proposed-recovery-and-disposable-rehearsal). The first UTC clock read after the reply was `2026-12-01T20:28:44Z`. The approval applies to FrontComposer base `49722b7969ba042ccba02fb5b6bef0bd9d5ce032`, exact recovery tree `ce5f1c6fe72818c51d879b09a2686a44b5f4806c` and policy blob `bb4e5eedfaaa80df1648736eee47a200c58ebb2f`. [Role authority](../../../archive-v6/epic-16-context.md#named-authority-and-selected-incident-disposition--2026-11-15)

| Capacity | Decision |
| --- | --- |
| Architect | Approves the exact recovery tree and accepts the expected first comparison failure under the existing root selector seal. |
| Release Owner | Approves the exact recovery tree and accepts that same first comparison failure for this recovery. |
| FrontComposer maintainer | Approves the four root pin restores listed in the proposal. |
| CiCd owner | Approves the Builds and CiCd pin restores in the CiCd ownership scope. |

The rationale presented for both decisions was the exact local rehearsal. The recovery tree passed validation with 76 edges. The comparison from the current base to the reseal exited 1 with `consumer projection root source selectors changed`. The comparison from the reseal to an immediate documentation-only child passed with zero dependency changes and zero affected modules. This receipt accepts that specific expected first failure. Hosted activation requires a separate documentation-only push based on the published seal and successful CI and Quality on the activation commit. [Seal activation procedure](../../../../../eng/dependency-governance.md#activating-and-replaying-this-seal)

Repository-owner authorization to publish the seal and activation remains pending. Fresh native mutation evidence requires its own approved exact candidate after hosted dependency recovery. Story 16.3 and Epic 16 remain in progress. G-3 stays open pending separate migration preflight, timely capture and the three role-specific migration decisions.

## Recovery publication authorization and seal push — 2026-12-01

The repository owner, Jérôme Piquot (`jpiquot`), answered “yes” to the request to commit and push the approved seal to `main`, then publish a separate documentation-only activation and verify its hosted CI and Quality. The first UTC clock read after the reply was `2026-12-01T20:42:46Z`. The [previous approval](#dependency-recovery-approval-receipt--2026-12-01) governs the exact recovery tree and the first comparison failure.

The seal commit `b4e1a67ecd1b112bb984b40af056a964a9cad801` has the approved parent `49722b7969ba042ccba02fb5b6bef0bd9d5ce032` and exact tree `ce5f1c6fe72818c51d879b09a2686a44b5f4806c`. Each restored pin resolved to its exact commit on GitHub before publication. Pinned Commitlint and the pre-commit guard passed. Standalone graph validation passed with 76 edges. The local push comparison exited 1 with the approved refusal, `consumer projection root source selectors changed`. The distinct fast-forward push landed the seal, which was read back from `refs/heads/main`. [Seal commit](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b4e1a67ecd1b112bb984b40af056a964a9cad801) · [Seal push CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46740977259/attempts/1)

The commit containing this record activates the published seal as its immediate parent. The activation changes only the Story 16.3 record and Epic 16 context. Hosted CI must produce the handoff for that exact push and Quality must pass on the same commit. Story 16.3 and Epic 16 remain in progress. Fresh native mutation evidence and the G-3 migration preflight remain pending.

## Hosted dependency recovery verification — 2026-12-01

The first push's CI completed as failed on seal `b4e1a67ecd1b112bb984b40af056a964a9cad801`. Its build and tests passed. Dependency governance refused object acquisition with the previously accepted `consumer projection root source selectors changed` error. The downloaded evidence archive matched GitHub's SHA-256 `d02cdcd2ac2cfd1013551e28097b6a61194d2b431f7bf9296a0a1a8f27907f1c`. [Seal CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46740977259/attempts/1) · [Failure evidence](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46740977259/artifacts/15538947093)

The second push advanced `main` directly from the seal to documentation-only activation `87bb575c17cadffd3ca34fcf833bb79371ee4420`, tree `81974aab75889e5fa6fb57df3d892faeb0c873ab`. At `2026-12-01T21:23:56Z`, GitHub showed both push workflows successful on that exact head and attempt 1. Quality passed all eight jobs, including the infrastructure governance gate that failed before the reseal. A fresh remote ref read confirmed `main` at the activation commit. [Activation commit](https://github.com/Hexalith/Hexalith.FrontComposer/commit/87bb575c17cadffd3ca34fcf833bb79371ee4420) · [Activation CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46742848617/attempts/1) · [Activation Quality](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46742847818/attempts/1)

The verified hosted graph evidence matches the local replay, with zero dependency changes, zero affected modules and evidence digest `4d54c88bde6b8a0ca4fc919fef393d3f1ec4da836a381b237e4b5205934b97df`. The graph and handoff archives matched GitHub's archive digests. The release handoff passed `python3 eng/dependency_handoff.py verify-ci --live` for the seal, activation and run `46742848617/1`. Its JSON SHA-256 is `5322ab424ab82cb5adb13019b2dc3dc6940d8da5f347fe9416a2ed9025333c38`. [Graph evidence](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46742848617/artifacts/15538298909) · [Release handoff](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46742848617/artifacts/15538978557)

Dependency recovery is verified. The four local submodule checkouts remain at their pre-recovery revisions. An exact native mutation run still requires separate authorization and evidence. Story 16.3 and Epic 16 remain in progress. G-3 stays open pending separate migration qualification.

## Fresh native mutation authorization and dispatch — 2026-12-01

Jérôme Piquot (`jpiquot`) answered “I authorize” to the request for a separate fresh native mutation run after hosted dependency recovery. The first UTC clock read after the reply was `2026-12-01T22:13:23Z`. The candidate is FrontComposer `87bb575c17cadffd3ca34fcf833bb79371ee4420`, tree `81974aab75889e5fa6fb57df3d892faeb0c873ab`, already qualified by the exact hosted CI and Quality runs above. The live `main` ref matched the candidate before and after the dispatch. [Candidate tree and inputs](https://github.com/Hexalith/Hexalith.FrontComposer/tree/87bb575c17cadffd3ca34fcf833bb79371ee4420/references)

The workflow is `.github/workflows/mutation-property-nightly.yml`, blob `65c47b5907bc543030b729fb53b16f25fd3b08a6`. Both mutation workers and the aggregate use `mcr.microsoft.com/dotnet/sdk@sha256:7913685c883a29dd8ba79da96172f5c6b29ed9be706ebe95935e3ef45f19c9c1`. Root Builds is `4fb65c16f5129bea6024f3ac554b39520c7cfcd9`. The separately resolved `Hexalith.Builds/Github/initialize-build@main` action must be read from the job logs. Builds `main` was observed at `a22f775d9a96b6cf5e4f065bf8ed24106577ba99` before dispatch.

GitHub recorded the single manual dispatch from `jpiquot` at `22:14:06Z`. Run `46757540338`, attempt `1`, was pending on the exact candidate behind scheduled run `46725572230` on `49722b79`. No pending run existed at dispatch. The scheduled run's evidence has its own source identity. The fresh attempt must establish the [complete native evidence](#required-evidence-on-one-fresh-candidate) under its own run and attempt. Story 16.3 and Epic 16 remain in progress. G-3 stays open. [Authorized native mutation run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/attempts/1) · [Earlier scheduled run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46725572230/attempts/1)

## Fresh run startup and lifecycle evidence — 2026-12-02

GitHub recorded the preceding scheduled run complete at `2026-12-02T01:26:21Z`. Its Happy-path job ended as cancelled at its six-hour job limit. All three initial jobs of manual attempt `46757540338/1` started at `01:26:24Z` on the approved `87bb575c17cadffd3ca34fcf833bb79371ee4420` candidate. The two workers passed HTTPS container setup and advanced to native execution. [Prior scheduled run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46725572230/attempts/1) · [Fresh attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/attempts/1)

The fresh lifecycle job passed restore, the Release 10,000-sequence lifecycle property and artifact validation. The archive SHA-256 `92e04c87b291f1d273bfd935686d7d0809298aed3259d535f251e8a1869a5a38` matches GitHub. The TRX records one passing property and zero failures. The evidence JSON records the replay seed `14353353193103675111,15041880761863167617,0`. The job log resolves the build initialization action to `a22f775d9a96b6cf5e4f065bf8ed24106577ba99` and confirms the selected Builds checkout `4fb65c16f5129bea6024f3ac554b39520c7cfcd9`. Worker and aggregate qualification remains pending. [Lifecycle job](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/job/143140118738) · [Verified lifecycle artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/artifacts/15559264099)

## Fresh native mutation outcome — 2026-12-02

GitHub closed attempt `46757540338/1` as cancelled at `2026-12-02T07:31:10Z`. The attempt ran on approved FrontComposer `87bb575c17cadffd3ca34fcf833bb79371ee4420`. A fresh remote ref check after completion still showed that commit on `main`. [Completed attempt](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/attempts/1)

| Job | Verified outcome |
| --- | --- |
| [Error-handling](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/job/143140119315) | Passed at `78.15%` against the `60%` floor. The native report has 1,993 Killed, 471 Survived, 87 NoCoverage, and 3 Timeout across 2,554 live mutants. The strict audit records 764 nonexecuted invalid compile candidates. The hosted finite check admitted all 825 expected identities with zero failures. |
| [Happy-path](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/job/143140119240) | The worker recorded 2,499 mutants scheduled for testing and was still invoking test runs at `07:26:12Z`. The six-hour limit cancelled it during native execution at `07:26:24Z`. Its publication contains only the executable provenance and digest manifest. The `80%` floor has no final score or report from this attempt. |
| [Lifecycle properties](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/job/143140118738) | Restore, the Release 10,000-sequence property and artifact validation passed. The archive, TRX and replay details are recorded above. |
| [Aggregate](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/job/143293369757) | Verified both worker publications and recovered the Error-handling strict audit. The missing Happy-path JSON report caused strict and overall finite validation to fail. The complete-segments check failed independently because the Happy-path worker was cancelled. |

Both workers and the aggregate passed HTTPS container setup with Python `3.14.4` and GNU patch `2.8`. All four job logs resolve the Builds initialization action to `a22f775d9a96b6cf5e4f065bf8ed24106577ba99`. The two worker private-build receipts are equal and the independent aggregate rebuild emitted the same digest, `07c76f5a419d8457cdf850ecbc5f9f9e3ce2789c244fe820ef3673babe0710f7`.

The worker and aggregate ZIP SHA-256 digests matched GitHub. Worker file digests matched their publication manifests and the aggregate publication-input audit. The strict audit binds Error-handling input `9a4d72d1c27323048803b0734584dc7a39fdda664921f43299f86d0d1de7ccaa` to output `0c2d372ee3f5016a10d2395b5a273e05b952f356cd0460efb4a5e72b29b55439`. The hosted finite audit binds that exact output and ledger `bdcf532b82dd546e89a752375d528a346a23ca803b2be710ad59d54a97f72e47`. [Error-handling worker archive](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/artifacts/15567909502) · [Happy-path worker archive](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/artifacts/15581096374) · [Aggregate audits](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/46757540338/artifacts/15580998990)

Native mutation qualification remains open because the exact Happy-path cohort did not finish. The FrontComposer maintainer and Architect own disposition of the repeated hosted runtime limit. A future qualification still requires complete paired native reports, strict validation, finite admission and lifecycle evidence on one authorized candidate and attempt. Story 16.3 and Epic 16 remain in progress. G-3 stays open for the separate migration preflight and decisions.


## Migration provenance

[Original source at the migration checkpoint](https://github.com/Hexalith/Hexalith.FrontComposer/blob/26e62843352389622b9633a6a79d7fbfcb9ccbfd/_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md).

**Traces:** R1. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

As the EventStore maintainer, FrontComposer maintainer, and Release Owner,
I want to approve or reject the exact EVT-ID-1 tuple through durable receipts,
So that migration readiness reflects named owner judgment over the evidence actually tested.

**Acceptance Criteria:**

**Given** EVT-ID-1 contains a complete immutable tuple and live provider/AppHost results
**When** each required owner reviews it
**Then** each durable receipt cites the exact record digest and states approve or reject
**And** a missing, stale, role-inferred, or tuple-mismatched receipt leaves G-3 open.

**Given** a valid EVT-XFER-1 exists
**When** approval receipts are evaluated
**Then** the named receiving owner substitutes only for the transferred role and all other required owners still sign
**And** the transfer record is cited without being treated as migration approval.

**Given** all required receipts approve the same current tuple
**When** the successor record is finalized
**Then** migrationApprovalClaimed may become true and governance can recognize that exact tuple as approved
**And** later tuple drift immediately requires new evidence and approval rather than inheriting this decision.

**Given** any owner rejects the tuple
**When** corrective work is required
**Then** a new bounded residual identifies the compatibility or evidence deficiency
**And** EVT-ID-1, prior identity records, and completed historical stories remain immutable.

**Given** the owners review the existing candidate-bound packet
**When** the decision is recorded
**Then** receipts reference its artifacts and hashes rather than reproducing them
**And** no additional evidence workflow is created solely for approval.

## Approved dependency recovery and activation — 2026-12-04

Jérôme Piquot (`jpiquot`) answered “approve” for the exact recovery tree `924a894b3b82e69bdabdb877ba6826b4186411bc` on base `fa6c3d9bf3bc638e38d8938b3b45dbe94a406b50` and accepted the expected first-push refusal under the existing Platform projection. He separately answered “yes” to publishing the seal and a documentation-only activation on `main` and verifying hosted CI and Quality. The first UTC clock read after that publication authorization was `2026-12-04T20:08:35Z`. Neither reply authorizes migration approval, a mutation dispatch, or product publication.

The recovery restores the ten governed gitlinks from `abe01099ecf82857d0c0bacd867d4fb07a37f21f` and reseals the current consumer configuration without changing the product, workflow, or project bytes. The policy blob is `5546b64a4ccc1741d121aefa5e74f296329082fc`. All ten restored module SHAs resolved on GitHub before publication. Pinned Commitlint, the pre-commit guard, and exact seal graph validation passed, with 76 edges and nine selectors. The first push published [seal 9f58a61b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9f58a61b476cd435b1cf94a342fd2a66757a8c36) as the immediate child of the approved base.

[Seal push CI](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/47415763121/attempts/1) passed build and tests and failed the mandated dependency-governance step with the approved refusal, `consumer source projection owner pin changed`. The [failure artifact](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/47415763121/artifacts/15884602780) matched GitHub’s archive SHA-256 `92c8dba8d46f46171b4cbd0518e7b9d22f78f137868129a6a6b149dcaa4f2755`.

The commit containing this record is the separate documentation-only activation and is the immediate child of the seal. No dependency selector, consumer configuration, workflow, or policy bytes change in this activation. Hosted CI must produce the handoff on this exact push, and Quality must pass on the same commit. Story 16.3 and Epic 16 remain in progress. Fresh native mutation evidence and the separately authorized G-3 migration preflight and decisions remain outstanding.
