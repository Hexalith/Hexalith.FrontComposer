---
title: "Sprint Change Proposal for 2026-11-29 Readiness Gate Reconciliation"
date: "2026-11-29"
scope: "Moderate"
status: "approved and applied to planning"
type: "change-proposal"
created: "2026-11-29"
---

# Sprint Change Proposal — 2026-11-29 Readiness Gate Reconciliation

## 1. Issue Summary

The November 29 implementation readiness recheck returned **FAIL** at commit `23c5417e3f66e4c7224dd103525e9dcba4a9c431` (current working tree based on `3534155e`) and halted the `sprint-status.yaml` refresh due to three unresolved planning-artifact discrepancies: [Implementation readiness recheck](../implementation-readiness/implementation-readiness.md#readiness-recheck--2026-11-29)

1. **High — G-8 single-owner approval path conflict:** [Story 17.10](../archive-v6/epics.md#story-1710-a--gov-j-revalidate-gov-1-on-one-unchanged-candidate), [architecture.md](../architecture-frontcomposer/architecture-frontcomposer.md#fr-24-release-evidence-architecture), and the [GOV-1 spine](../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#deferred) specify one non-squashed protected-main PR with the sole Release Owner's GitHub-verified approval commit when `len(release_owner_logins) == 1`, and require a second approval-projection PR only when `len(release_owner_logins) >= 2`. However, [prd.md](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates), the [Epic Requirements Inventory](../archive-v6/epics.md#requirements-inventory), the [Builds handoff](../g2-hexalith-builds-inline-pre-publish-gate-request.md#gov-1-split-implementation-gate), the [GOV-1 implementation record](../../implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md#gov-1-split-implementation-gate), and [FC-DEP-1](../../contracts/shared-catalog-dependency-governance-2026-07-19.md) still mandate a second projection PR for every approval.
2. **High — Story 17.3 and upstream handoff workflow-ownership conflict:** [Story 17.3](../archive-v6/epics.md#story-173-i--gov-b-select-the-accepted-split-publication-topology) acceptance criteria, the body of the [Builds handoff](../g2-hexalith-builds-inline-pre-publish-gate-request.md), and the [GOV-1 implementation record](../../implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md) still pin the caller to a two-job Builds `domain-release.yml` reusable revision. [AD-19](../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#ad-19--adopted-build-and-publication-are-privilege-separated) assigns the read-only builder in `release.yml` and the protected publisher in same-repository `release-publish.yml` to FrontComposer, while Hexalith.Builds supplies the owner-accepted pinned actions revision (`EXT-BUILDS-1`).
3. **Medium — OI-16 missing terminal-disconnection delivery item:** With `ProjectionFallbackPollingIntervalSeconds = 0`, [PRD FR-12](../prd-frontcomposer/prd-frontcomposer.md#fr-12-maintain-projection-freshness-and-realtime-behavior) / [OI-16](../prd-frontcomposer/prd-frontcomposer.md#122-open-items-and-approved-work-mapping) and [UX-SS-1 (`SS-50`)](../ux-frontcomposer/ux-frontcomposer.md#ux-ss-1---state-by-surface-acceptance-matrix) / [UX-AM-1 (`AM-32`)](../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix) assign the Framework maintainer truthful visible copy and one polite status announcement on terminal disconnection, with UX and QA verification before Story 17.16 evaluates OI-16. [Story 17.17](../archive-v6/epics.md#story-1717-i-fix-navigation-status-labels-and-pending-command-text) covers only `FL-1`, `FL-2`, and `F3`, leaving `SS-50`/`AM-32` untracked.

Because five files in the nine-source governance register (`prd.md`, `prd-addendum-2026-09-08.md`, `architecture.md`, `shared-catalog-dependency-governance-2026-07-19.md`, `g2-hexalith-builds-inline-pre-publish-gate-request.md`, and `gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md`) are updated by this reconciliation or its register-link refresh, the [Story 17.1 nine-source digest register](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-after-the-2026-11-29-prd-update) must also be refreshed for Story 17.12 (`GOV-ACCEPT-2`).

## 2. Impact Analysis

- **Epic Impact:** Only **Epic 17** is affected. Epics 1–15 are `done`; Epic 16 (`16.3` `in-progress`) is unaffected; Delivered History in `../archive-v6/epics.md` remains untouched.
- **Story Impact:**
  - **Story 17.3 (`GOV-B`):** Align user story, `EXT-BUILDS-1` prerequisite note, and AC1/AC3 with AD-19 FrontComposer workflow ownership and pinned Builds actions while preserving `EXT-BUILDS-1` as the external blocker and keeping the November 29 dependency qualification note intact.
  - **Story 17.12 (`GOV-ACCEPT-2`):** Point to the refreshed nine-source governance digest snapshot in `spec-17-1-reconcile-publication-governance-sources.md`.
  - **Story 17.16 (`PRD-APP-1`):** Require focused `SS-50`/`AM-32` evidence from Story 17.18 alongside `FL-1`/`FL-2`/`F3` evidence from Story 17.17 before closing OI-16.
  - **Story 17.17:** Preserved unchanged (`FL-1`, `FL-2`, `F3`, existing title, slug, and anchors).
  - **New Story 17.18 (`[I] Show Terminal Projection Disconnection Truthfully`):** Added to Epic 17 as `backlog`, sequenced ahead of Story 17.16.
- **Artifact Conflicts:**
  - **PRD (`prd.md`, `prd-addendum-2026-09-08.md`):** No MVP scope change. Update G-8 (§0.1), §7 G-8 conformance evidence, G-4/OI-16 links to Story 17.18, and active Story 17.1 digest-register links.
  - **Architecture (`ARCHITECTURE-SPINE.md`, `architecture.md`, `shared-catalog-dependency-governance-2026-07-19.md`):** Spine is authoritative and unchanged. `architecture.md` already reflects AD-19 and single-owner approval; only its Story 17.1 digest-register link updates. FC-DEP-1 aligns Decision 19 and Verification wording with the spine's owner-count approval protocol.
  - **UX (`../ux-frontcomposer/ux-frontcomposer.md`):** Already specifies `SS-50` and `AM-32`; no UX contract change needed.
  - **Governance, Handoff & Tracking (`../g2-hexalith-builds-inline-pre-publish-gate-request.md`, `gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md`, `epic-17-context.md`, `spec-17-1-reconcile-publication-governance-sources.md`, `sprint-status.yaml`):** Reconciled for G-8 approval protocol, AD-19 workflow/actions ownership, Story 17.18 tracking, and refreshed nine-source digests. `nonconformance-register-2026-09-08.md` and `docs/release-trusted-publishing.md` remain unchanged.
- **Technical Impact:** Planning reconciliation edits zero production code or CI workflows. Runtime implementation for Story 17.18 is bounded to the projection `Disconnected` state copy and single polite `AM-32` announcement when `ProjectionFallbackPollingIntervalSeconds = 0`, verified with focused bUnit/deterministic tests.

## 3. Recommended Approach

**Selected Path:** **Option 1 — Direct Adjustment** (Moderate scope).

- **Rationale:** The GOV-1 spine (AD-19 and the owner-count approval protocol) and UX contracts (`SS-50`/`AM-32`) are already adopted and internally consistent. Direct adjustment aligns the remaining stale companion planning records and adds one bounded implementation story (**Story 17.18**) ahead of Story 17.16 without disrupting Story 17.17's scope, slug, or links.
- **Alternatives Rejected:**
  - *Option 2 (Rollback):* Not viable — reverting AD-19 or single-owner approval would restore the NuGet OIDC credential conflict and the GitHub HTTP 422 self-approval deadlock.
  - *Option 3 (PRD MVP Review):* Not viable — no MVP goal, functional requirement, or security invariant is compromised; all three findings are reconciliation and backlog-tracking gaps.
- **Effort & Risk:** Planning/documentation alignment is **Low** effort and **Low** risk. Story 17.18 implementation and focused bUnit verification are **Low** effort. Primary risk is stale digest references for Story 17.12 if any registered source is edited after recomputation; mitigated by updating all six active digest links before recomputing and verifying all nine Git-clean blob IDs and SHA-256 values.
- **Timeline Impact:** Unblocks `/bmad-sprint-planning` readiness gate immediately; Story 17.18 can run in parallel with Story 17.17 and independent of the external `EXT-BUILDS-1` prerequisite.

## 4. Detailed Change Proposals

### 4.1 PRD & Addendum

| Artifact & Section | Before | Proposed Change | Rationale |
| --- | --- | --- | --- |
| `../prd-frontcomposer/prd-frontcomposer.md` §0.1 G-8 (L39) | Requires `the unchanged evidence PR, and the distinct approval-projection PR pass.` | Require the spine's owner-count approval protocol: one unchanged protected-main PR with the sole Release Owner's GitHub-verified approval commit when `len(release_owner_logins) == 1`, or an unchanged evidence PR with an independent Release Owner review followed by a distinct approval-projection PR when `len(release_owner_logins) >= 2`. | Aligns PRD G-8 with GOV-1 spine and Story 17.10 (Finding 1). |
| `../prd-frontcomposer/prd-frontcomposer.md` §7 G-8 conformance evidence (L590) | Retains artifacts `through both protected approval PRs` and says `Both PR checks must retrieve and verify the originals.` | Retain artifacts through the applicable protected approval PR(s) under the owner-count protocol, and require each required live PR check to retrieve and verify the originals. | Removes mandatory two-PR wording in §7 (Finding 1). |
| `../prd-frontcomposer/prd-frontcomposer.md` §0.1 G-4 (L45) & §12.2 OI-16 (L750) | Cites Story 17.17 only; assigns `SS-50`/`AM-32` to Framework with no tracked story link. | Cite [Story 17.18](../archive-v6/epics.md#story-1718-i-show-terminal-projection-disconnection-truthfully) for `SS-50`/`AM-32` terminal-disconnection implementation and UX/QA verification alongside Story 17.17. | Links PRD OI-16/G-4 directly to the tracked delivery story (Finding 3). |
| `../prd-frontcomposer/prd-frontcomposer.md` G-2 (L35), D-11 (L709), OI-7 (L741) & `../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md` §2 (L54) | Link to `#source-digests-after-the-2026-11-29-prd-update`. | Update anchor to `#source-digests-after-the-2026-11-29-readiness-reconciliation`. | Keeps GOV-ACCEPT-2 references bound to the refreshed nine-source snapshot. |

### 4.2 Epics & Stories (`../archive-v6/epics.md`)

| Section | Before | Proposed Change | Rationale |
| --- | --- | --- | --- |
| Requirements Inventory — Additional Requirements (L180) | Requires `an unchanged evidence PR, and a distinct approval-projection PR`. | Require the spine's owner-count approval protocol (single-owner verified-commit PR or multi-owner evidence PR + approval-projection PR); unsigned or unverified single-owner approval fails the gate. | Aligns epic requirements with GOV-1 spine (Finding 1). |
| Epic 17 Implementation Notes (L393) | Notes Story 17.17 only before Story 17.16. | Note Story 17.18 for FR-12/NFR-8/SM-8 `SS-50`/`AM-32` terminal disconnection alongside Story 17.17 before Story 17.16 assesses OI-16. | Tracks both UX/Framework OI-16 delivery items in Epic 17 overview (Finding 3). |
| `EXT-BUILDS-1` & Story 17.3 (`GOV-B`, L4221–4254) | Describes `EXT-BUILDS-1` as a split-publication reusable contract and pins Story 17.3's caller to a two-job Builds revision. | Define `EXT-BUILDS-1` as the owner-accepted immutable Builds actions revision in AD-16 lineage supporting FrontComposer's `release.yml` builder (`build-publication-candidate`) and same-repository `release-publish.yml` protected publisher (`publish-publication-candidate` under `production`). Update Story 17.3 user story, AC1, and AC3 to bind both FrontComposer workflow blobs and every invoked Builds action pin/checkout through AD-12 delayed policy activation, rejecting unaccepted revisions or cross-repo two-job reusable substitution, while preserving AC2, AC4, and the Nov 29 dependency qualification note. | Reconciles Story 17.3 and `EXT-BUILDS-1` with AD-19 (Finding 2). |
| Story 17.12 (`GOV-ACCEPT-2`, L4489) | Links to `#source-digests-after-the-2026-11-29-prd-update`. | Update anchor to `#source-digests-after-the-2026-11-29-readiness-reconciliation`. | Binds Story 17.12 to the refreshed nine-source register. |
| Story 17.16 (`PRD-APP-1`, L4596) | Requires focused evidence from Story 17.17 only. | Require focused evidence for `FL-1`/`FL-2`/`F3` from Story 17.17 and `SS-50`/`AM-32` terminal projection disconnection from Story 17.18. | Gates OI-16 closure on both delivery stories (Finding 3). |
| **New Story 17.18** (after L4636) | Absent. | Add `### Story 17.18: [I] Show Terminal Projection Disconnection Truthfully` owned by Framework maintainer with UX/QA verification, with Given/When/Then ACs covering `ProjectionFallbackPollingIntervalSeconds = 0`, truthful `Disconnected` visible status without polling copy, zero fallback polls/automatic restarts (`SS-50`), single polite `"Live updates are unavailable."` announcement per surface/connection epoch with suppression of repeated closed-state renders (`AM-32`), and focused bUnit/deterministic evidence under PRD §7 before Story 17.16. | Closes the OI-16 backlog gap without disrupting Story 17.17 (Finding 3). |

### 4.3 Architecture, Upstream Handoff & Governance Records

| Artifact & Section | Before | Proposed Change | Rationale |
| --- | --- | --- | --- |
| `../architecture-frontcomposer/architecture-frontcomposer.md` (L403) | Links to `#source-digests-after-the-2026-11-29-prd-update`. | Update anchor to `#source-digests-after-the-2026-11-29-readiness-reconciliation`. | Keeps architecture projection linked to the current nine-source snapshot. |
| `shared-catalog-dependency-governance-2026-07-19.md` (L176–178, L301–302) | Cites `approval-projection protocol` / `missing authenticated approval projection`. | Cite the spine's owner-count approval protocol (single-owner verified-commit PR or multi-owner review plus approval-projection PR) and fail closed on missing or unverified owner-count approval evidence. | Keeps FC-DEP-1 consistent across all nine registered governance sources (Finding 1). |
| `../g2-hexalith-builds-inline-pre-publish-gate-request.md` (L6–10, L34–40, L68–101, L136–137, L174–199, L218–220) | Body specifies a two-job Builds `domain-release.yml` reusable and mandatory two protected PRs; only the final 2026-11-19 note mentions FrontComposer's workflow + Builds actions. | Reconcile target surface, required upstream outcome (`EXT-BUILDS-1`), §1–§3, closure bundles 1–2, and unresolved owner decisions with AD-19 (FrontComposer owns `release.yml` builder + same-repository `release-publish.yml` protected publisher; Builds supplies owner-accepted pinned actions in AD-16 lineage; pre-Nov-19 `domain-release.yml` contract retained explicitly as historical context) and update `## GOV-1 Split Implementation Gate` to the spine's owner-count approval protocol. | Eliminates internal and cross-document contradictions in the upstream handoff (Findings 1 & 2). |
| `gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md` (L51–53, L109–114, L137–142, L154–158, L170–171, L181–186, L193) | States the Builds reusable exposes both jobs (`EXT-BUILDS-1` split-reusable revision) and unconditionally requires two protected PRs for conformance approval. | Align Authority, AC 4, Implementation Work Remaining, and Unresolved Owner Decisions with AD-19 FrontComposer workflow ownership + Builds pinned actions (`EXT-BUILDS-1`), and align AC 8, Implementation Work Remaining, and `## GOV-1 Split Implementation Gate` with the spine's owner-count approval protocol. | Eliminates both high-severity contradictions in the GOV-1 implementation record (Findings 1 & 2). |
| `epic-17-context.md` (L27, L55, L57) | Omits Story 17.18; links to previous digest snapshot. | Add Story 17.18 to `## Stories` and `## Cross-Story Dependencies` (Framework + UX/QA for `SS-50`/`AM-32` ahead of Story 17.16), and update the Story 17.12 digest-register anchor. | Keeps Epic 17 execution context aligned. |
| `spec-17-1-reconcile-publication-governance-sources.md` (after L568) | Latest table is `## Source digests after the 2026-11-29 PRD update`. | Append `## Source digests after the 2026-11-29 readiness reconciliation` containing freshly computed Git-clean LF-normalized SHA-256 digests and Git blob IDs for all nine governance sources after edits land. | Satisfies Story 17.12 (`GOV-ACCEPT-2`) digest reproduction requirement (Finding 1). |
| `sprint-status.yaml` (L306–309) | Tracks Story 17.17 only; no entry for Story 17.18. | Add `17-18-i-show-terminal-projection-disconnection-truthfully: backlog` under `epic-17` and update the Story 17.16 comment to reference both Story 17.17 (`FL-1`, `FL-2`, `F3`) and Story 17.18 (`SS-50`, `AM-32`). | Tracks the new backlog item per Checklist 6.4 (Finding 3). |

## 5. Implementation Handoff

**Change Scope Classification:** **Moderate** — requires planning/governance document reconciliation, backlog addition (Story 17.18), sprint-tracker update, and Story 17.12 nine-source digest refresh.

| Recipient | Responsibility | Success Criteria |
| --- | --- | --- |
| **Product Owner / Developer (immediate planning execution)** | Apply all approved Section 4 edits across PRD, addendum, `epics.md`, `architecture.md`, FC-DEP-1, Builds handoff, GOV-1 record, `epic-17-context.md`, `sprint-status.yaml`, and append the recomputed nine-source digest table to `spec-17-1-reconcile-publication-governance-sources.md`. | `python3 eng/validate-story-artifacts.py` passes; all nine recorded Git blob IDs and LF-normalized SHA-256 values reproduce from the working tree; all 38 FRs trace cleanly; `sprint-status.yaml` is valid YAML; `/bmad-sprint-planning` readiness gate passes cleanly. |
| **FrontComposer Framework Maintainer (Story 17.18)** | Implement truthful visible `Disconnected` status copy and single polite `AM-32` announcement when `ProjectionFallbackPollingIntervalSeconds = 0`, preserving zero fallback polls and zero automatic restarts. | Focused bUnit/deterministic tests prove `SS-50` and `AM-32` with zero polling/restart requests and zero duplicate announcements per connection epoch. |
| **UX & QA (Story 17.18 & OI-16)** | Verify the Story 17.18 terminal-disconnection acceptance case on the candidate alongside Story 17.17 (`FL-1`, `FL-2`, `F3`) and record results under PRD §7 before Story 17.16 evaluates OI-16. | Story 17.17 and Story 17.18 records contain deterministic test commands, counts, source revision, and CI links supporting OI-16 closure. |
| **Hexalith.Builds Owner & FrontComposer Release Owner (`EXT-BUILDS-1` / Story 17.3)** | Deliver and accept the immutable Builds actions revision in AD-16 lineage supporting FrontComposer's `release.yml` builder and same-repository `release-publish.yml` protected publisher; keep Story 17.3 blocked until `EXT-BUILDS-1` lands. | Owner-accepted Builds actions revision enters AD-16 lineage and Story 17.3 activates both FrontComposer workflow blobs and pinned Builds actions via AD-12 delayed policy activation. |
| **Product Owner & Release Owner (Story 17.12 / `GOV-ACCEPT-2`)** | Reproduce all nine refreshed governance-source blob IDs and SHA-256 values from the reviewed commit and record a dated acceptance decision. | Dated `GOV-ACCEPT-2` receipt cites the exact committed nine-source identities. |

## Planning Approval Receipt — 2026-11-29

The requesting user approved this Sprint Change Proposal on November 29, 2026, with the reply `"yes"`. The approval adopts and applies all Section 4 planning, governance, handoff, context, sprint-tracking, and nine-source digest-register changes across Findings 1, 2, and 3.

## Verification

- `python3 eng/validate-story-artifacts.py`: passed (`Story artifact validation passed.`).
- `uv run .agent/skills/bmad-sprint-planning/scripts/sprint_plan.py generate --dry-run`: `ok: true`, `in_sync: true`, 17 epics, 142 stories, 176 preserved entries, 0 changes, 0 orphans, 0 illegal transitions (the 5 parser warnings refer only to existing overview and historical headings).
- `uv run .agent/skills/bmad-sprint-planning/scripts/sprint_plan.py validate`: passed.
- Nine-source governance digest register ([Story 17.1 readiness-reconciliation snapshot](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-after-the-2026-11-29-readiness-reconciliation)): all 9/9 Git blob IDs (`git hash-object`) and Git-clean LF-normalized SHA-256 values reproduced from the working tree on base `3534155e6721b5f8b8ae2f8f7527eddba150ca6b`.
- All 38 functional requirements match between the `../archive-v6/epics.md` Requirements Inventory and FR Coverage Map.
- All active planning and Epic 17 context links now point to the refreshed nine-source digest snapshot and Story 17.18.
- A full implementation-readiness recheck via `/bmad-sprint-planning` remains the next verification step to clear the gate.
