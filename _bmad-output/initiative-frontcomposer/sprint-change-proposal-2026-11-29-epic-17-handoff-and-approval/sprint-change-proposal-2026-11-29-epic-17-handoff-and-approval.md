---
title: "Sprint Change Proposal for Epic 17 handoff and approval criteria"
date: "2026-11-29"
scope: "Minor"
status: "applied to planning"
type: "change-proposal"
created: "2026-11-29"
---

# Sprint Change Proposal — Epic 17 handoff and approval criteria

## 1. Issue summary

The sprint readiness check at `4f252900` found two conflicts between Epic 17 acceptance criteria and the November 29 GOV-1 architecture. Story 17.6 required a v3 handoff on every authenticated release run. Story 17.10 required two protected PRs for every approval. Those criteria could reject valid deferred runs and prevent completion under a single-Release-Owner policy. The Epic 17 handoff also gave observed external publication as the trigger for an incident, omitting the case where publication started, external inspection found zero published bytes, and a required archive was missing. [Story 17.6](../archive-v6/epics.md#story-176-i--gov-e-validate-handoff-v3-and-typed-append-only-attempt-state) · [Story 17.10](../archive-v6/epics.md#story-1710-a--gov-j-revalidate-gov-1-on-one-unchanged-candidate) · [GOV-1 architecture](../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md)

## 2. Impact analysis

The corrections affect Epic 17’s backlog and the handoff used by implementers. Stories 17.8 and 17.13 consume the existing incident classification and retention rules. Story 17.12’s reviewed nine-source set is unaffected because the edited planning and handoff files are outside that set. The PRD, GOV-1 architecture, UX contracts, and MVP already express the intended scope. Implementation will use the existing release handoff, classifier and conformance checks. [FR-24](../prd-frontcomposer/prd-frontcomposer.md#fr-24-publish-only-evidence-classified-package-artifacts) · [Architecture projection](../architecture-frontcomposer/architecture-frontcomposer.md#fr-24-release-evidence-architecture) · [Source register](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-after-the-2026-11-29-prd-update)

## 3. Applied approach

Align the two existing stories and the Epic 17 handoff with AD-15 and the owner-count approval protocol. The planning correction is low effort and fits the current story sequence. The main implementation risk is letting malformed or missing evidence bypass the ordered classifier, or applying the wrong approval path for the packet’s owner count. Both outcomes belong in the existing GOV-E and GOV-J evidence. `EXT-BUILDS-1` continues to govern Story 17.3 and caller activation. [Epic 17 dependencies](../archive-v6/epic-17-context.md#cross-story-dependencies)

## 4. Detailed changes

| Artifact | Before | Applied change |
| --- | --- | --- |
| Epic 17 requirements inventory and Story 17.6 acceptance criteria | Every run was required to upload a v3 handoff. | Require one artifact with the v3 handoff and authenticated CI copy when CI authentication succeeds. When no CI handoff was authenticated, the deferred sentinel is the sole normative member. Verify incident precedence when publication started with zero external bytes and a missing required archive. |
| Story 17.10 acceptance criteria and evidence note | Every approval required an independent PR review and a second projection PR. | Require one protected PR with the sole Release Owner’s GitHub-verified approval commit when the active policy names one owner. Require an independent Release Owner review and a second protected projection PR when it names at least two owners. Each applicable live check authenticates the original evidence. |
| Epic 17 implementation handoff | The handoff repeated the mandatory two-PR sequence and described incident classification by observed external publication. | Project both approval paths, both handoff archive forms, and AD-15 incident precedence into the implementation context. |

## 5. Implementation handoff

- **Developer and Release Owner, 17.6.** Verify the authenticated v3 archive, a valid deferred sentinel, invalid or mixed handoff evidence, and a started publication with no external bytes and a missing archive. Preserve the selected attempt disposition and append-only record.
- **Architect, Release Owner, and Security reviewer, 17.10.** Verify both owner-count branches against their active policies. Run the applicable live checks against one unchanged candidate and the original packet, raw outputs and five report/sidecar pairs.
- **Sprint tracking.** The same story IDs, ordering, statuses, and upstream prerequisites still apply. Verify the tracking entries against the reconciled plan.

The user requested the correction after the readiness findings. This record documents the planning edits. Release conformance and owner decisions remain governed by their existing evidence requirements.

## Verification

The readiness recheck found both conflicts resolved against the GOV-1 architecture. BMAD dry-run and scratch regeneration each found 17 epics and 141 stories, preserved all 175 tracking entries, and found no changes or orphans. The five parser warnings refer to existing overview and historical headings. The live tracker and scratch copy both passed YAML validation. Repository story-artifact validation passed, and all nine governance-source blob IDs and SHA-256 values matched the working tree.
