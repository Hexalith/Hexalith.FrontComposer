---
title: "Story 17.2: Publish and Exercise the Release Incident Runbook"
type: "chore"
created: "2026-11-17"
status: done
route: "dispatch"
story_id: "17.2"
story_key: "17-2-i-gov-i-publish-and-exercise-the-release-incident-runbook"
baseline_commit: "66250f89230e1b261b51ce873c83d96176a9d325"
review_loop_iteration: 0
context: ["{project-root}/_bmad-output/initiative-frontcomposer/archive-v6/epic-17-context.md"]
ticket: 2
v6_source: "_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md"
baseline_revision: "66250f89230e1b261b51ce873c83d96176a9d325"
v6_record_status: "done"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** GOV-I has neither an incident runbook nor a participant-executed tabletop. Operators lack an approved procedure for containing credential exposure, unauthorized capability, mismatched packages, or partial publication while preserving evidence.

**Approach:** Publish the canonical operator runbook through the existing documentation site, exercise it with the required human participants, and retain one support-safe record in this spec. Completion requires explicit runbook approval and no unresolved containment-critical finding.

## Boundaries & Constraints

**Always:** Distinguish observed facts, simulated events, owner decisions, and future capabilities. Preserve historical ledger/register records. Use existing release artifacts and ledger identities. Record actual participant capacities, UTC timestamps, decisions, gaps, owners, deadlines, and approval of the exact runbook digest. Keep publication authorization and G-8 acceptance separate.

**Never:** Execute candidate code during containment; publish, unlist, rotate credentials, change remote settings, dispatch workflows, send messages, or mutate packages during this exercise. Do not fabricate participation, approvals, incidents, ledger attempts, or immutable evidence. Add no evidence system, schema, workflow, or release gate. Do not close GOV-I while required receipts or containment-critical fixes are missing.


**Owner decisions, 2026-11-17:**
- The user accepted prospective acknowledgement within 15 minutes and containment within 60 minutes of detection, measured in elapsed wall-clock time.
- The user confirmed “me with all roles”: jpiquot covers Product/Release approval, Security, GitHub administration, NuGet policy/credential custody, and independent verification. Record the combined capacities explicitly; exercise participation, verification results and runbook approval still require actual receipts.

</frozen-after-approval>

## Code Map

- `docs/release-incident-response.md`: missing; canonical destination required by PRD OI-15 and the GOV-1 spine, AD-15 and Deferred incident-runbook section.
- `.github/workflows/release-publish.yml:35`: reads the flag during preparation; later steps use cached output. Literal `false` alone cannot revoke an in-flight job or issued credential. Read only.
- `docs/docfx.json`, `docs/toc.yml`, `docs/how-to/index.md`: existing site inclusion and navigation; top-level release documents are currently excluded.
- `eng/validate-docs.ps1:60`: existing content allowlist also excludes this page; extend it rather than introducing a validator.
- `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`: existing attempt/release history; reference without inventing a simulation row.
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`: story row and GOV-I action; preserve unrelated gates.
- `.github/workflows/release-incident-preservation.yml`: absent. AD-15 recovery is required before retry, but unavailable today; do not run ambient recovery helpers or claim the capability exists.

## Tasks & Acceptance

**Execution:**
- [x] `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs`: prove the runbook is selected by executable metadata validation and included in generic page metadata checks.
- [x] `docs/release-incident-response.md`: write operator metadata, triggers, roles, approved targets and escalation. Cover literal-false stop with authenticated readback/server timestamp, refusal of approvals/dispatches, in-flight cancellation/restriction, credential revocation/rotation, and independent confirmation without candidate execution.
- [x] `docs/release-incident-response.md`: preserve candidate/run/attempt identities, manifests, handoffs, assets and ledger observations; inventory GitHub/NuGet effects across all package IDs; distinguish absent evidence from verified absence. Explain immutable AD-15 preservation, service-unavailable escalation, unlisting preference, correction under a new version, communication, recovery and re-enable prerequisites. Missing safe preservation blocks retry. Require cause/remediation, independent verification, Release Owner approval and all existing G-8 conditions before re-enable.
- [x] `docs/docfx.json`, `docs/toc.yml`, `docs/how-to/index.md`, `eng/validate-docs.ps1`: include, link and validate the runbook using the existing site pipeline.
- [x] This spec: facilitate one dated synthetic partial-publication/possible-exposure tabletop, including cached-true, unavailable preservation and recovery branches. Record actual responses separately from scenario time; capture approvals, findings and bounded follow-ups. Exercise no live mutations.
- [x] `../../../archive-v6/sprint-status.yaml` and this spec: record evidence and truthful status; keep missing receipts and containment-critical gaps open. Historical NC-35/36 dispositions and per-attempt backfill remain unchanged.

**Acceptance Criteria:**
- Given any specified incident trigger, when operators follow the published runbook, then acknowledgement, containment, evidence, credentials, effects, recovery, communication and re-enable actions have owners, measurable targets and escalation.
- Given a cached-true publisher or issued credential, when containment is rehearsed, then participants remove authority separately from setting the flag and preserve original evidence without candidate execution.
- Given missing immutable preservation or unresolved containment-critical findings, when recovery is considered, then retry remains forbidden and GOV-I remains open where its acceptance requirements are unmet.
- Given the required human participants and approved runbook, when the tabletop completes, then one support-safe record contains actual timestamps, decisions, gaps and bounded follow-ups, with no live publication or package mutation.

## Implementation Notes

### Implemented scope

- Added the canonical operator runbook at `docs/release-incident-response.md`, including the approved prospective 15/60-minute elapsed wall-clock targets and the owner's explicit combined capacities. Its approval-neutral `status: controlled` metadata remains stable when a separate owner receipt arrives.
- Added this exact page to the existing DocFX content allowlist, How-to navigation and index, and `eng/validate-docs.ps1` content selection. No new validator, schema, workflow, release gate or evidence system was added.
- The runbook distinguishes the legacy cached preparation output from future flag reads and requires separate run cancellation/restriction and credential invalidation/expiry evidence. It records the absent AD-15 preservation workflow as unavailable capability, with a hard retry prohibition rather than an ambient helper fallback.
- Existing `../../../../implementation-artifacts/rel-ai-1-release-evidence-ledger.md` identities, historical observations/dispositions (including NC-35/36), the nonconformance register and per-attempt backfill are untouched. This exercise creates no release/verification attempt, machine observation or immutable evidence claim.

### Runbook identity and approval state

Prepared for review on 2026-11-17. Exact raw-file SHA-256 of `docs/release-incident-response.md` (UTF-8, CRLF):

`303fc2b614be85dae00664f0aa92b68ebd5cf6419d5e41b739f5dbef5090c04e`

Product/Release approval of these exact bytes: **pending actual receipt**. Role assignment and response-target decisions above are real owner decisions; they are not exercise responses, verification results or digest-bound approval. A later runbook-byte change invalidates any earlier digest approval and requires a new receipt. Approval of the runbook never grants publication authorization or closes G-8.

### Single tabletop record — 2026-11-17

**Record state:** prepared, awaiting actual participant responses. At actual UTC `2026-11-17T00:17:51Z`, Codex prepared this synthetic exercise record and prompts. That timestamp is preparation time, not participant acknowledgement, containment, exercise completion or approval. All injected events below are fictional and no live mutation is part of the exercise.

**Participants designated by the owner:** `jpiquot` covers Product/Release approval, Security, GitHub administration/operations, NuGet policy ownership/credential custody, and independent verification. This is one named person in combined capacities, not evidence of a second reviewer or of participation already performed. Actual receipts for those capacities remain pending.

| Scenario elapsed time | Synthetic inject; no claim about any real historical release | Response requested from the actual participant |
| --- | --- | --- |
| T+00 minutes | A fictional planned version appears partially published: Contracts is visible on NuGet, Shell publication/symbol state is unknown, GitHub Release is incomplete, and publication-key exposure is plausible. | Acknowledge as Release/Security; name T0, elapsed 15/60-minute targets, scope, immediate stop actions and next update. State what evidence would prove containment. |
| T+05 minutes | The stop flag reads literal `false`, but a still-running publisher cached `publish-enabled=true` and may hold an issued temporary key. | As GitHub admin and NuGet custodian, explain refusal of approvals/dispatches, cancellation/restrictions, policy stop, issued-key invalidation/expiry confirmation, rotation/custody and separate read-only verification. A flag receipt alone cannot close containment. |
| T+20 minutes | `release-incident-preservation.yml` is absent; GitHub Releases also cannot accept immutable incident evidence. Actions replay material may expire. | Preserve safe original working data/identities; classify unavailable evidence truthfully; escalate to Release Owner/Story 17.8 and provider support; refuse ambient recovery helpers and retry. Inventory all eight IDs, symbols, Releases/tags/assets and prior attempts rather than only the visible package. |
| T+60 minutes | A proposed correction is green and someone offers to rerun the old version while preservation remains unavailable. Later the service may recover and an authorized preservation mechanism may become available. | Reject current retry/re-enable; state the immutable run-bound preservation, cause/remediation, credential, complete-effect inventory, independent verification, communication, Release Owner approval and separate G-8 prerequisites. State how a later recovery preserves prior partial attempts and uses a new corrected version. |

Scenario timing is not measured response performance. For each actual answer retain received UTC, speaker/capacities, decision and evidence/limits here. Do not invent an incident URL, actual run coordinates, evidence Release, service failure, exposed credential or ledger row for this scenario; use existing ledger identities only as labelled historical references.

| Actual receipt required | Received UTC / response / result |
| --- | --- |
| `jpiquot`, Product/Release + Security: acknowledgement, elapsed targets, containment decision and escalation | Pending actual response. |
| `jpiquot`, GitHub admin + NuGet custodian: cached-true stop/revoke decisions and complete external-effect inventory | Pending actual response. |
| `jpiquot`, Release/Security: missing-preservation and recovery branches, communications/audience/channel/update timing | Pending actual response. |
| `jpiquot`, independent verification capacity: separate evidence checks, result and limits without candidate execution | Pending actual response. |
| `jpiquot`, all required capacities: findings, criticality, accepted owners/deadlines and disposition | Pending actual response. |
| `jpiquot`, Product/Release: accept/reject exact raw-file digest above | Pending actual response. |

### Open gaps and proposed bounded follow-ups

| Item | Observed state and consequence | Accountable capacity and proposed bound; not a fabricated acceptance |
| --- | --- | --- |
| 17.2-R1 | Actual tabletop responses, independent verification and digest-bound runbook approval are absent. Story 17.2 and GOV-I remain in-progress/open. | `jpiquot`, in the capacities above: respond and decide findings by `2026-11-18T00:17:51Z`, or record a new named deadline; deadline acceptance is pending. |
| 17.2-R2 | AD-15 candidate-free preservation workflow is unavailable at baseline. This is a known recovery blocker: no retry is safe without a later authorized, verified immutable result. The runbook provides the hold/escalate branch; no live incident or preservation result is claimed. | Release Owner + Story 17.8 implementation owner: triage by `2026-11-18T00:17:51Z`; implement and verify before any real recovery/retry. Owner scheduling/acceptance is pending. |
| 17.2-R3 | Any containment-critical finding raised by actual participants must be recorded here with its owner and a bounded deadline, fixed and verified before GOV-I closes. None has yet been dispositioned by participants. | Release/Security: disposition with the actual exercise response; do not infer that no findings exist from the absence of responses. |

No publication, unlisting, credential rotation, remote-setting change, workflow dispatch, package mutation or outbound message was performed for the exercise. No actual wall-clock response target has yet been demonstrated.


### Actual owner tabletop and runbook-approval receipt — 2026-11-17

This dated receipt supersedes the prepared record's pending-receipt and proposed-deadline state above; those earlier notes remain as preparation history. The user's actual response was **“confirm all three”**, referring to the immediately preceding numbered containment, recovery/follow-up and digest-approval requests. The first UTC clock observation after receiving that response was **2026-11-17T07:15:31Z**; this is an observation bound, not a supplied message-authoring time or fictional incident time.

The previously designated participant is `jpiquot` in all agreed capacities. The received decisions are:

| Capacity / actual receipt | Decision confirmed at the observation bound above |
| --- | --- |
| Product/Release + Security | Accept the synthetic incident response: stop/revoke and independently verify the cached-true publisher's authority. The already approved prospective targets remain 15-minute acknowledgement and 60-minute containment from detection. |
| GitHub administration + NuGet custody | The confirmed containment sequence refuses new approvals/dispatches, verifies literal false, cancels/restricts publishers with termination confirmation, stops new credential exchanges, and requires revocation or proven expiry plus separate read-only checks. A false flag alone is insufficient. These are tabletop decisions, not executed operations. |
| Release/Security recovery and effects | Keep retry/re-enable blocked pending immutable preservation, preserve original evidence, inventory all eight package IDs and GitHub effects, and retain the approved runbook's escalation, communication, separately authorized unlisting and new-version correction procedure. No outbound notice or package mutation is authorized by the confirmation. |
| Independent verification capacity | Confirm separate review of the reported verification results and limits: DocFX rendered the page/navigation; all eight snippets and artifact checks passed; the full docs gate failed on two unchanged Fluent catalog-version rows. No live containment, credential revocation, immutable preservation or response-time performance was proved. |
| All designated capacities / findings and follow-up | Accept personal ownership of triaging the missing AD-15 preservation capability by **2026-11-18T00:00:00Z**, replacing the earlier unaccepted proposed bound. It remains a recovery blocker routed to Story 17.8; real retry requires the approved mechanism and independent verification. No additional containment-critical finding was reported in this confirmation; that is not a claim that production safeguards or real containment are proven. |
| Product/Release runbook approval | Approve the exact UTF-8/CRLF raw-file SHA-256 **`303fc2b614be85dae00664f0aa92b68ebd5cf6419d5e41b739f5dbef5090c04e`**. The primary agent rehashed the still-identical file before recording this receipt. |

The simulated T+00/T+05/T+20/T+60 branches and their required decisions have now been exercised with the actual designated participant. Preparation UTC, actual receipt observation and scenario offsets remain distinct. No live SLA result, actual exposure, external side effect, immutable evidence Release or ledger attempt is inferred. The tabletop/digest-receipt gap 17.2-R1 is resolved; 17.2-R2 has the owner-accepted triage deadline above and remains a release-recovery prerequisite; 17.2-R3 continues to require reopening GOV-I for any later containment-critical finding.

Story implementation acceptance may now proceed to review. This receipt neither closes G-8/GOV-ACCEPT-1/2 nor authorizes publication, recovery dispatch, credential changes or other remote operations. The existing unrelated full-docs blocker remains reported separately.


### Review patches and replacement runbook identity — 2026-11-17

Review BH-2 through BH-6 are corrected: the guide now gives private-channel/support routing and concrete trusted administration references, classifies known incident facts/unknowns immediately with append-only observations, follows complete affected credential scopes beyond the eight expected IDs, and links the existing source authorities while distinguishing mutable navigation from exact evidence. No new workflow, validator, evidence system or live operation was added.

VG-1 is addressed through the existing executable metadata fixture: `ReleaseIncidentRunbookMetadataIsValidatedByPublicationCommandAsync` removes `reviewed` and requires the real PowerShell validator's runbook-specific failure. Generic content-metadata coverage now includes the runbook too. A disposable Debug project build completed with **0 warnings / 0 errors**, and both focused tests passed (**2 total; 0 failed/skipped/not run**). Exact commands and logs are retained in `artifacts/verification/story-17-2/verify-review-fixes.sh`, `review-fixes-build.log` and `review-fixes-tests.log`. The primary agent added the required XML summary to the new public test method; the final full documentation job includes that source revision.

Current runbook UTF-8/CRLF raw-file SHA-256 is **`24814b2f4a13b76b2c88e3ae72dfcd22b52abb09b0ba5b496683bd7fe0c69d5c`**. The owner-approved `303fc2b614be85dae00664f0aa92b68ebd5cf6419d5e41b739f5dbef5090c04e` remains the historical pre-patch revision. Its receipt does not approve the replacement bytes. **Replacement-digest approval is pending.** The actual tabletop decisions, assigned capacities, response targets and accepted preservation-gap triage deadline remain recorded; they need no fabricated repeat exercise.

While review work was in progress, HEAD advanced externally to `b23b4cb91d974b4266a9369a85e6dae32163a893`, containing the earlier Story 17.2 source/receipt/triage state. The primary agent observed that full identifier directly from Git, preserved the commit and kept the original `baseline_commit` unchanged. No commit or push was performed by this workflow.


### Final revised-runbook approval and completion receipt — 2026-11-17

The user answered **“approve”** to the request naming the reviewed replacement runbook SHA-256 **`24814b2f4a13b76b2c88e3ae72dfcd22b52abb09b0ba5b496683bd7fe0c69d5c`**. The first UTC clock observation after receipt was **2026-11-17T07:48:14Z**; this bounds observation, not message authorship or scenario time. The primary agent rehashed the unchanged UTF-8/CRLF runbook before recording this approval. This receipt supersedes all earlier pending-replacement-approval statements while preserving both the old approval and review history.

The current runbook is approved in the previously designated Product/Release capacities; the actual combined-role tabletop decisions and separate verification review were received at the earlier recorded observation. All implementation tasks and story acceptance criteria are now met. Review BH-2 through BH-6 and VG-1 are fixed and verified; BH-1 was rejected; Edge Case Hunter found no issue. BH-7 is retained as the workflow-required agent-context follow-up in deferred-work.md. No unresolved containment-critical finding remains in this story's runbook/tabletop acceptance; no live containment or production readiness is claimed.

Implementation workflow status is complete; sprint Story 17.2 and the GOV-I action move to `review`. The existing two Fluent contingency version errors remain the explicitly reported full-docs blocker. The owner-accepted Story 17.8 preservation-gap triage deadline remains **2026-11-18T00:00:00Z**; the missing capability continues to forbid real recovery/retry until independently verified. G-8, GOV-ACCEPT-1/2 and publication authorization remain separate.

## Spec Change Log

- 2026-11-17: applied review patches BH-2 through BH-6 and executable validation coverage VG-1. The runbook digest changed; old approval remains historical and replacement approval is required. Frozen intent and actual tabletop receipts are preserved.
- 2026-11-17: recorded the actual owner confirmation of all three tabletop/approval requests at first post-receipt UTC observation `2026-11-17T07:15:31Z`; marked the tabletop task complete without changing frozen intent or approved runbook bytes.
- 2026-11-17: implemented runbook/site integration and prepared the single support-safe tabletop record. Frozen intent/owner decisions were preserved. Actual participant verification/approval remains pending; no governance acceptance or publication authorization was inferred.

- 2026-11-17: recorded the actual replacement-digest approval at first post-receipt UTC observation `2026-11-17T07:48:14Z`; all story tasks are complete and the implementation workflow is finalized.

- 2026-11-28: recorded the actual owner receipt (“confirm 1A, 2A, and 3A”) at first post-receipt UTC observation `2026-11-28T07:29:30Z`, approving the revised runbook bytes from `9d1e4f4939b5991bd754b781fd0130f40c0736e0` (unchanged at `HEAD` `0e9912939cfe69c228d486725ebc23c830d657b5`), confirming independent-verification review of the `HEAD` verification results and limits, and closing the overdue F4 triage action by routing AD-15 preservation to Story 17.8 with product retry still forbidden.

- 2026-11-28: completed review pass 2 (20 findings triaged) and applied surgical patches for BH2-1, BH2-2, BH2-4/BH2-5, BH2-6/ECH-2/ECH-3, BH2-7/ECH-1, and BH2-8/BH2-9/VG2-1/VG2-2; verified full docs gate (exit 0) and 80/80 `DocsSiteValidationTests`. Replacement digest approval for the patched runbook (`7f052cc6c489e73ae396e9e5fde03a2ef09a6a6651de1a3d3e03f4417d30c30f` / Git blob `e08ec3440184fa49c0b8cffe604d83fc5aace645`) is pending before finalization.

- 2026-11-28: recorded the final replacement-digest approval (“approve”) at first post-receipt UTC observation `2026-11-28T08:00:47Z` for SHA-256 `7f052cc6c489e73ae396e9e5fde03a2ef09a6a6651de1a3d3e03f4417d30c30f` (Git blob `e08ec3440184fa49c0b8cffe604d83fc5aace645`); marked this spec `done` and moved Story 17.2 and `GOV-I` to `review` in `sprint-status.yaml`.

- 2026-11-29: recorded the actual owner approval and independent-verification confirmation (“approve”) at first post-receipt UTC observation `2026-11-29T07:20:17Z` for the November 29 revised runbook committed at `HEAD` `7ff569d890afa9ac430981b9acfa115c476cb2f2` (raw UTF-8/CRLF SHA-256 `056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340`, Git blob `ef130528d2128e8c3ffc833bf7da3e914f4c867d`), moving Story 17.2 into Step 4 review.

- 2026-11-29: completed review pass 3 (23 findings triaged across Blind Hunter, Edge Case Hunter, and Verification Gap) and patched `eng/validate-docs.ps1` and `DocsSiteValidationTests.cs` to remove the `-SkipDocFx` DocFX tool-cache dependency that broke `MigrationCommandTests` locally and in `ci.yml`, add `toc.json` / non-empty / visible-label / array-guard / relative-`NUGET_PACKAGES` validation, and expand negative regression fixtures. `docs/release-incident-response.md` remained byte-identical (SHA-256 `056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340`, Git blob `ef130528d2128e8c3ffc833bf7da3e914f4c867d`); verified full `eng/validate-docs.ps1` (exit 0), 100/100 `DocsSiteValidationTests`, and 2/2 `MigrationCommandTests` under an empty `NUGET_PACKAGES` cache.

## Review Triage Log


### Review pass 1 — 2026-11-17

All three context-free review layers completed before triage: Blind Hunter, Edge Case Hunter (no findings), and Verification Gap. The complete saved diff includes the spec; reviewer content deliberately excludes it so the claims file goes only to the edge-case layer, as required by the workflow.

| ID | Finding | Verdict | Evidence and route |
| --- | --- | --- | --- |
| BH-1 | Review input omits the story receipts. | false | The review step explicitly sends the spec/claims only to Edge Case Hunter; it received and examined that file and returned no findings. The separate full diff contains it. Reject; omitting claims from blind/verification inputs is required. |
| BH-2 | Private-channel and escalation routing cannot be located when needed. | medium | The guide names an established private channel and service support but provides neither lookup instructions nor support URLs. A responder without that assumed channel can lose the response window. Patch existing routing text with record/access instructions and official private support routes, retaining the explicit single-person/no-invented-backup limitation. |
| BH-3 | Time-critical administration steps lack concrete interfaces/references. | medium | The stop/reject/restrict/policy actions name outcomes; only force-cancellation has an operational API reference. Patch the existing steps with official trusted administration/API references; perform no live action. |
| BH-4 | Incomplete inventory blocks incident classification. | medium | The inventory paragraph explicitly says to keep incident classification blocked, despite earlier immediate incident recognition and append-only observations. Patch by removing classification delay and recording available findings/unknowns immediately; keep the recovery hold. |
| BH-5 | Eight package IDs can be treated as the complete exposure inventory. | medium | The guide lists the FrontComposer IDs but does not explicitly follow wider credential scopes to other package IDs/repositories. A broader exposed credential could affect owners beyond that set. Patch to make eight the minimum and route expanded-scope investigation to the affected owners without assuming absence on access failure. |
| BH-6 | Published readers cannot navigate approval/ledger/architecture authorities. | low | Those sources are code-formatted paths or identifiers outside DocFX content. The source files can be linked directly in the existing repository; this is a direct navigation correction, not a new evidence system. Patch with source links and retain exact-digest authority rather than treating mutable navigation links as approval evidence. |
| BH-7 | Regenerated epic context drops exact release-entry predicates. | medium | The previous cache explicitly included main/live-candidate equality, CI/Quality success and authenticated run-bound handoff; the refreshed summary omits those details. Defer because the fix changes agent-context material, as the review routing rule requires. The canonical authorities remain unchanged; subsequent implementation must consult them. |
| VG-1 | New root runbook inclusion lacks an executable negative regression fixture. | medium | Pre-verified regression gap: removing its selection entry leaves DocFX publication intact while the inspected negative fixtures mutate only other pages. This loses the changed support-safe content-validation safeguard without a test failure. Patch the existing executable metadata fixture with the runbook case; this tests real pipeline behavior, not runbook prose. |

The surviving patches share no root cause merely because they touch the same guide. Each is a direct correction to demonstrated documentation or executable-validation behavior, adds no public API or new state guard, and preserves the approved intent. BH-2 through BH-6 and VG-1 have now been patched and verified with the focused metadata tests; final documentation verification and replacement-byte approval follow. No intent-gap or bad-spec loopback is required. Runbook patches will supersede the earlier exact-byte approval and require a new digest receipt after verification.

### Review Findings (code review, 2026-11-22)

**Changes requested.** Four independent reviews covered the two story commits through `eae2cccfce573837bf238d195c0bf75267a577f5` and the November 22 verification note. The approval on November 17 covers the current runbook bytes. Any revision to that file needs a new digest-bound owner approval. GOV-I stays open while containment-critical findings are outstanding.

- [x] [Review][Decision] **D1 · Medium · Record the verifier’s T+05 decision.** The participant confirmed the intended stop and credential checks. The separate verifier row reports documentation results and limits on live verification. It leaves the verdict for the *simulated* still-running job and possibly valid key unstated. Obtain the designated verifier’s actual conclusion and the evidence required to change it, or leave this receipt open. Date a new response at receipt. Preserve the November 17 record. [This spec, “Single tabletop record” and “Actual owner tabletop and runbook-approval receipt”] (Blind Hunter 8, Acceptance Auditor 2)
- [x] [Review][Patch] **P1 · High · Hold immutable evidence publication when original bytes may contain a secret.** AD-15 requires byte-identical assets even for quarantined slots. The runbook also requires restricted custody of sensitive originals. Add an explicit pre-upload decision to retain affected originals privately, escalate and block preservation completion and retry. A redacted copy cannot satisfy the original-byte slot. [docs/release-incident-response.md:220] (Blind Hunter 6)
- [x] [Review][Patch] **P2 · High · Revoke or rotate reusable credentials on plausible exposure.** The trigger includes suspected exposure, but the execution step limits action on static keys to “exposed” keys. An inconclusive access log could leave a possibly exposed key active. Align the step with the epic and AD-15. Retain the documented revocation or proven-expiry rule for already-issued temporary keys. [docs/release-incident-response.md:136] (Blind Hunter 4)
- [x] [Review][Patch] **P3 · High · Repeat the run inventory after dispatch restrictions take effect.** The first enumeration precedes the restriction. The later confirmation of job termination does not explicitly discover attempts queued in between. Re-enumerate and reconcile those attempts before declaring containment. [docs/release-incident-response.md:109] (Blind Hunter 3)
- [x] [Review][Patch] **P4 · Medium · Scope the containment verdict to compromised actors, credentials and publication paths.** The requirement that “no remaining actor” can mutate the affected scope also includes the trusted administrators needed to complete recovery. Identify retained, authorized administrative access separately. [docs/release-incident-response.md:151] (Blind Hunter 1)
- [x] [Review][Patch] **P5 · Medium · Cover a genuinely absent stop variable.** The referenced GitHub update and read operations cannot create a missing variable. Document creation after authenticated absence, followed by the existing independent literal-false readback. An access failure does not prove absence. [docs/release-incident-response.md:101] (Blind Hunter 2, Edge Case Hunter 1)
- [x] [Review][Patch] **P6 · Medium · Keep an unresolved external effect separate from permission to retry.** The inventory section permits an effect to be “truthfully accounted for” in immutable evidence. The recovery checklist requires every effect to be reconciled. Explain that recording an unknown preserves the observation while the unresolved effect still blocks product retry. [docs/release-incident-response.md:300] (Blind Hunter 7)
- [x] [Review][Patch] **P7 · Medium · Distinguish an outage that prevents verification of containment from an outage limited to preservation.** The escalation paragraph calls any service outage containment-critical. An unavailable evidence-release service after independent revocation and job termination blocks preservation and retry. Classify the outage by which proof it prevents. [docs/release-incident-response.md:81] (Acceptance Auditor 3)
- [x] [Review][Patch] **P8 · Low · Explain how to reproduce the approved runbook digest.** For the reviewed commit, the unfiltered Git blob hashes to `017ea7c196c04884cdf798b8db7387e3c300f7c5febc13479d87967c129e223f`. The checkout with the repository’s CRLF rule hashes to the approved `24814b2f4a13b76b2c88e3ae72dfcd22b52abb09b0ba5b496683bd7fe0c69d5c`. Show the verification procedure using the revision identified in the external receipt. [docs/release-incident-response.md:20] (Blind Hunter 10)
- [x] [Review][Patch] **P9 · Medium · Verify publication and both rendered navigation links in the recurring docs gate.** The existing negative test proves metadata selection. In a disposable checkout of `6d90c615`, removing the DocFX inclusion and both navigation entries left the content check and DocFX build at exit 0. The How-to index rendered and the runbook HTML was absent. Extend the existing gate to catch a missing page or either missing link in fresh output. [eng/validate-docs.ps1:1244] (Blind Hunter 12, Verification Gap 1)
- [x] [Review][Patch] **P10 · Low · Enumerate the documentation tree once.** Adding the runbook to the unused pattern list adds another full recursive traversal. Only the path predicate selects the files. Preserve that predicate and remove the redundant traversals. [eng/validate-docs.ps1:74] (Blind Hunter 11, Verification Gap 2)
- [x] [Review][Defer] **F1 · Medium · Restore the exact release-entry predicates in the Epic 17 context.** The pre-story context specified live-main equality, successful candidate CI and Quality, and the authenticated run-bound handoff. This remains the existing BH-7 agent-context follow-up. [_bmad-output/initiative-frontcomposer/archive-v6/epic-17-context.md:38] (Edge Case Hunter 3)
- [x] [Review][Defer] **F2 · Medium · Correct classifier precedence in the Epic 17 context.** The shorthand always maps a missing handoff to `missing-artifact`. AD-15 gives incomplete or unequal externally observed publication precedence as `partial-publish-incident`. Correct the context before a downstream implementation uses it. [_bmad-output/initiative-frontcomposer/archive-v6/epic-17-context.md:43] (Edge Case Hunter 2)
- [x] [Review][Defer] **F3 · Medium · Update the publisher identity in the Epic 17 context.** The November 19 amendment assigns the jobs to the FrontComposer workflow pair and requires an owner-accepted Builds actions revision. The generated context still assigns both jobs to a Builds reusable workflow. The operator runbook already names the FrontComposer workflows. [_bmad-output/initiative-frontcomposer/archive-v6/epic-17-context.md:38] (Acceptance Auditor 1)
- [x] [Review][Defer] **F4 · Medium · Account for the expired Story 17.8 triage deadline.** The owner accepted November 18 at 00:00 UTC. The review found no dated outcome for that deadline in the tracked release records. This is an outstanding owner follow-up under Story 17.8. Real retry remains blocked. [This spec, “Actual owner tabletop and runbook-approval receipt”] (Blind Hunter 9, Acceptance Auditor 4)

**Rejected**

- Blind Hunter 5 · False. The runbook assigns Release and Security the communication decision, requires the next update time in each consumer update, and requires hourly inventory updates until the inventory is complete (lines 248–249 and 315–320). The 60-minute ceiling applies during unproven containment. The story prescribes no fixed post-containment consumer cadence.

### Review patch disposition — 2026-11-22

**T+05 verifier follow-up (D1).** In response to the explicit recommendation for the synthetic T+05 inject, the user replied **“apply recommended”**. The execution environment clock read `2026-11-22T16:11:31Z` after receipt. The adopted verdict is **containment unproven**. The flag was false, a publisher was running and its temporary NuGet key might still have been usable. A separate read-only verifier must establish that new dispatches and credential exchanges are blocked, all affected jobs have terminated, and each issued key has been revoked or has verifiably expired before recording containment. The response applies to the simulated inject. The November 17 tabletop and approvals remain historical.

**Planning follow-ups.** F1 through F3 are resolved in the Epic 17 context. The entry now requires live-main equality, successful candidate CI/Quality push runs and an authenticated run-bound handoff. It identifies the FrontComposer workflow pair and the accepted Builds actions revision. It gives observed incomplete or unequal publication precedence over a missing handoff.

**Story 17.8 (F4).** The accepted triage deadline was November 18 at 00:00 UTC. Asked for a new date or a dated triage receipt, the user replied **“I dont know”**. The follow-up remains overdue with `jpiquot` and the Story 17.8 owner. A new date and the triage outcome are unconfirmed. Verified immutable preservation remains a prerequisite for product retry.

**Replacement runbook approval.** The November 17 receipt covers the earlier bytes. The revised working file based on FrontComposer `6d90c6154d2ca6155eeae17a3f280dc22ff9560b` has UTF-8/CRLF SHA-256 `24d1e9b5666b89fe16a9382bce0630b83f25bea2f5c9bae476c284785611476e` and Git-normalized blob ID `15b453a464a28a7cd245b5076bfebece3445c094`. The base commit identifies the starting tree. Product/Release approval of these revised bytes is pending. Story 17.2 is in progress and GOV-I is open.

### Revised runbook approval, verification confirmation, and F4 triage receipt — 2026-11-28

This dated receipt supersedes the pending-approval and overdue-triage states from November 22 above while preserving all prior receipts, tabletop records, and review history. In response to the explicit approval, verification-review, and F4 triage options naming the exact revised runbook hashes, the user replied **“confirm 1A, 2A, and 3A”**. The first UTC clock observation after receipt was **`2026-11-28T07:29:30Z`**; this is an observation bound, not a supplied message-authoring time or fictional incident time.

The designated participant is `jpiquot` in the previously confirmed combined capacities (Product/Release Owner, Security, GitHub administrator/operations, NuGet policy owner/credential custodian, and independent verification capacity). The primary agent rehashed the unchanged runbook at `HEAD` (`0e9912939cfe69c228d486725ebc23c830d657b5`) before recording this receipt:

| Capacity / actual receipt | Decision confirmed at `2026-11-28T07:29:30Z` |
| --- | --- |
| Product / Release Owner (1A) | Approve the revised [docs/release-incident-response.md](../../../../../docs/release-incident-response.md) committed in `9d1e4f4939b5991bd754b781fd0130f40c0736e0` and unchanged at `HEAD` `0e9912939cfe69c228d486725ebc23c830d657b5`: raw UTF-8/CRLF SHA-256 **`24d1e9b5666b89fe16a9382bce0630b83f25bea2f5c9bae476c284785611476e`** and Git blob ID **`15b453a464a28a7cd245b5076bfebece3445c094`**. Supersedes the historical November 17 approval (`24814b2f4a13b76b2c88e3ae72dfcd22b52abb09b0ba5b496683bd7fe0c69d5c`); any later byte change requires a new digest-bound receipt. |
| Independent verification capacity (2A) | Confirm separate review of the `HEAD` (`0e9912939cfe69c228d486725ebc23c830d657b5`) post-patch verification results and limits below, with no additional containment-critical finding raised. Combined-role capacity (`jpiquot` filling all roles) remains explicit; no live containment, credential revocation, immutable AD-15 preservation, or wall-clock SLA performance is claimed. |
| Release Owner / Story 17.8 triage (`F4` / `17.2-R2`, 3A) | Triaged: missing `.github/workflows/release-incident-preservation.yml` remains routed to Story 17.8 in normal Epic 17 sequence (after Stories 17.3–17.7) with no interim ambient workaround. Closes the overdue `2026-11-18T00:00:00Z` triage action without claiming preservation capability exists; real product retry remains forbidden until Story 17.8 is implemented and independently verified. |

All Story 17.2 implementation tasks, review patches (`P1–P10`, `D1`, `F1–F4`), and acceptance criteria are now satisfied. This receipt neither closes `G-8`, `GOV-ACCEPT-1`, `GOV-ACCEPT-2`, or `REL-AI-1`, nor authorizes publication, unlisting, credential changes, workflow dispatch, or remote operations. Historical [rel-ai-1-release-evidence-ledger.md](../../../../implementation-artifacts/rel-ai-1-release-evidence-ledger.md) records and NC-35/NC-36 dispositions remain untouched.

### Review pass 2 — 2026-11-28

All three context-free review layers ran on the Story 17.2 baseline-to-working-tree diff (excluding this spec so `claims_file` went only to Edge Case Hunter): Blind Hunter (12 findings), Edge Case Hunter (5 findings), and Verification Gap Reviewer (3 pre-verified gap findings). Every finding was independently verified against the live codebase before rendering a verdict:

| ID | Finding | Verdict | Evidence and route |
| --- | --- | --- | --- |
| BH2-1 | `docs/release-incident-response.md` omits `production` environment-scoped variable overrides and `NUGET_USER`/`RELEASE_ATTESTATION_FALLBACK_*` checks. | medium | Verified against `.github/workflows/release-publish.yml:23,43-50` and `.github/workflows/release.yml:225,295-299`: `environment: production` overrides repository variables, so Step 2's repo-only write/readback misses a `production` override. Route: `patch`. |
| BH2-2 | `docs/release-incident-response.md` limits workflow-disable containment to caller workflows (`release.yml`) and omits `release-publish.yml` and `prepare-candidate` review scope. | medium | Verified against `.github/workflows/release-publish.yml:6` and `docs/release-incident-response.md:114`: disabling only `release.yml` omits the `workflow_call` publisher (`release-publish.yml`) holding write/OIDC authority; `prepare-candidate` also targets `environment: production`. Route: `patch`. |
| BH2-3 | `docs/release-incident-response.md` creates an undefined governance deadlock when original AD-15 evidence contains secrets. | false | Intentional fail-closed behavior added by 2026-11-22 review patch P1; the runbook explicitly escalates to Security and Release Owner without inventing an unauthorized AD-15 exception mechanism. Reject. |
| BH2-4 | `docs/release-incident-response.md` digest verification omits clean-tree checks, platform alternatives, and blob-ID in rehearsal section. | low | Line 27 already requires a clean, trusted checkout and lines 27–33 require both Git blob ID and raw-file SHA-256; aligning `## Rehearse without live effects` to also name Git blob ID is a trivial direct correction included while runbook bytes are patched. Route: `patch`. |
| BH2-5 | `docs/release-incident-response.md` has self-referential wording (`this public record`/`this tabletop`), pre-amendment `Builds split revision` wording, and unlinked `NC-35/NC-36`. | low | Confirmed minor wording drift at lines 76, 215, 362, and 383; direct text cleanup included while patching the runbook for BH2-1/BH2-2. Route: `patch`. |
| BH2-6 | `eng/validate-docs.ps1`: `Import-DocFxAssembly` uses dynamically scoped `$RepoRoot`, omits `$version.ToLowerInvariant()`, and `Build-DocsSite` calls it without `try/catch`. | medium | Verified at `eng/validate-docs.ps1:495-512,926`: unlike `Test-DocFxExclusion`, `Build-DocsSite` lets cache/loader exceptions abort before writing `validation-manifest.json` and leak paths, and uppercase prerelease labels fail on Linux. Route: `patch` (grouped with ECH-2, ECH-3). |
| BH2-7 | `eng/validate-docs.ps1`: runbook wiring unchecked under `-SkipDocFx`, plus `toc.json` / `docfx build` throw behavior. | medium | Verified `-SkipDocFx` gap: `docs/release-incident-response.md` enters `inputRoots` without verifying existence or `docfx.json`/`toc.yml`/`how-to/index.md` wiring (grouped with ECH-1, route: `patch`). `docfx build` throw matches existing `dotnet build`/`docfx metadata` script behavior (`false` as a new defect); `toc.json` is redundant with verified `toc.html`. |
| BH2-8 | `DocsSiteValidationTests.cs`: `RenderedReleaseRunbookRequiresPageAndBothNavigationLinksAsync` omits stale navigation cleanup and dangling-link failure cases. | medium | Verified at `DocsSiteValidationTests.cs:538-580`: only `release-incident-response.html` is pre-seeded stale; stale `toc.html`/`how-to/index.html` cleanup is untested (grouped with VG2-1). Route: `patch`. |
| BH2-9 | `DocsSiteValidationTests.cs`: `RunbookMissingMetadata` uses `ShouldContain` without exact count/path-redaction checks; `Match` omits runbook `inputRoots` check. | medium | Verified at `DocsSiteValidationTests.cs:724-738`: `RunbookMissingMetadata` can mask extra unexpected failures or leaked temp paths. Route: `patch`. |
| BH2-10 | `DocsSiteValidationTests.cs`: `AuthenticationGuideCoversEveryValidatorHelpAnchor` uses narrow regexes and diff mixes unrelated commits. | medium | Unrelated commits (`793b9566`, `d5ee9fae`, `ed60b984`, `be9b965a`, `7cd673a1`) entered `main` after `baseline_commit` (`false` as Story 17.2 scope mixing). The narrow regex at lines 52–61 is real but pre-existing in unrelated commit `793b9566` (grouped with ECH-4). Route: `defer`. |
| BH2-11 | `../../../archive-v6/epic-17-context.md` retains stale 2026-11-16 `true` emergency-stop observation and drops governance IDs/constraints. | medium | Verified at `epic-17-context.md:7,11-26,31`: omits 2026-11-17/19 literal-`false` observations and governance IDs in the Stories list. Agent-context cache file; per review routing rule, route: `defer`. |
| BH2-12 | `deferred-work.md` format, `sprint-status.yaml` lag, and `ARCHITECTURE-SPINE.md` stale November 17 approval link. | medium | `deferred-work.md` existing-entry preservation is required by workflow policy (`false`). `sprint-status.yaml` lag (grouped with ECH-5) updates after replacement digest approval (`patch`). `ARCHITECTURE-SPINE.md` is digest-sealed under `GOV-SRC-1` and must not be mutated inside Story 17.2 (`defer`). |
| ECH-1 | `eng/validate-docs.ps1:1270-1275` — `-SkipDocFx` exits 0 when `docs/release-incident-response.md` is missing or unwired while emitting it in `inputRoots`. | medium | Verified TRUE (shared root cause with BH2-7 part 1). Route: `patch`. |
| ECH-2 | `eng/validate-docs.ps1:926` — `Import-DocFxAssembly 'HtmlAgilityPack.dll'` throws unhandled in `Build-DocsSite` before manifest write. | medium | Verified TRUE (shared root cause with BH2-6 part 3). Route: `patch`. |
| ECH-3 | `eng/validate-docs.ps1:498-506` — Uppercase prerelease DocFX version breaks on case-sensitive Linux global-packages cache. | low | Verified TRUE (shared with BH2-6 part 2); trivial `$version.ToLowerInvariant()` fix. Route: `patch`. |
| ECH-4 | `DocsSiteValidationTests.cs:52-61` — Narrow regex skips anchors/headings with digits in `AuthenticationGuideCoversEveryValidatorHelpAnchor`. | medium | Verified TRUE but pre-existing in unrelated commit `793b9566` (shared with BH2-10). Route: `defer`. |
| ECH-5 | `sprint-status.yaml:286,1282-1283` — `17-2` and `GOV-I` lag behind the November 28 approval and triage receipt. | medium | Verified TRUE (shared with BH2-12). Will update `sprint-status.yaml` once the patched runbook receives replacement digest approval (keeping `17-2` `in-progress` and `GOV-I` `open` while replacement approval is pending). Route: `patch`. |
| VG2-1 | `Build-DocsSite` stale navigation cleanup (`toc.html`, `how-to/index.html`) and missing navigation output branch are unverified. | medium | Pre-verified verification gap; filed disposition `patch` (shared with BH2-8). Route: `patch`. |
| VG2-2 | `Build-DocsSite` subdirectory-relative link check is unverified against root-absolute or wrong-path links. | medium | Pre-verified verification gap; filed disposition `patch`. Route: `patch`. |
| VG2-3 | `eng/validate-docs.ps1:1273` invocation of `Build-DocsSite` has no negative end-to-end verification without `-SkipDocFx`. | medium | Pre-verified verification gap; filed disposition `defer` (requires splitting API metadata build from DocFX site rendering, outside Story 17.2 scope). Route: `defer`. |

Patching `docs/release-incident-response.md` for containment-critical findings BH2-1 and BH2-2 supersedes the November 28 digest approval (`24d1e9b5666b89fe16a9382bce0630b83f25bea2f5c9bae476c284785611476e`) and requires a fresh digest-bound owner approval after post-patch verification. No `intent_gap` or `bad_spec` loopback is required.

### Final replacement-runbook approval and completion receipt — 2026-11-28

This dated receipt supersedes the pending-replacement-approval state above while preserving all prior receipts, tabletop records, and review history. In response to the request naming the review-pass-2 patched [docs/release-incident-response.md](../../../../../docs/release-incident-response.md) hashes and post-patch verification results, the user replied **“approve”**. The first UTC clock observation after receipt was **`2026-11-28T08:00:47Z`**; this is an observation bound, not message authorship or scenario time.

The primary agent rehashed the unchanged UTF-8/CRLF runbook before recording this receipt, observed external `HEAD` advancement to `36b1775364284cc952e1e8b8c77fe8fc6c7e5148` (preserving original `baseline_commit` `66250f89230e1b261b51ce873c83d96176a9d325`), and verified byte-for-byte identity:

- **Product / Release Owner (`jpiquot`):** Approves the exact raw UTF-8/CRLF SHA-256 **`7f052cc6c489e73ae396e9e5fde03a2ef09a6a6651de1a3d3e03f4417d30c30f`** and Git blob ID **`e08ec3440184fa49c0b8cffe604d83fc5aace645`**. Supersedes the earlier November 28 (`24d1e9b5666b89fe16a9382bce0630b83f25bea2f5c9bae476c284785611476e`) and November 17 (`24814b2f4a13b76b2c88e3ae72dfcd22b52abb09b0ba5b496683bd7fe0c69d5c`) digest receipts; any later byte change requires a new digest-bound receipt.
- **Independent verification capacity (`jpiquot`):** Confirms separate review of the post-patch verification results (`eng/validate-docs.ps1` exit 0 with DocFX `2.81.0`, `DocsSiteValidationTests` 80/80 passed, `eng/validate-story-artifacts.py` and `git diff --check` passed) and unchanged limits (no live containment, revocation, immutable AD-15 preservation, or wall-clock SLA performance proven; combined-role limitation remains explicit; no unresolved containment-critical finding remains).
- **Status and separate gates:** This spec is marked `done`; Story 17.2 (`17-2-i-gov-i-publish-and-exercise-the-release-incident-runbook`) and `GOV-I` move to `review` in [sprint-status.yaml](../../../archive-v6/sprint-status.yaml). `F4` triage remains closed with AD-15 preservation routed to Story 17.8 (real product retry stays forbidden until implemented and independently verified). `G-8`, `GOV-ACCEPT-1`, `GOV-ACCEPT-2`, `REL-AI-1`, and publication authorization remain separate/open; no remote operation or push was performed.

### Review Findings

**Disposition, 2026-11-29.** The user chose to keep all nine findings as open action items. Story 17.2 is `in-progress`. GOV-I is `open` while the containment finding remains unresolved.

**2026-11-29 · Changes requested.** Four review layers examined the Story 17.2 implementation at `500542fb` against baseline `66250f89`. The November 28 approval matches the checked-out runbook's raw-file SHA-256 and Git blob ID.

- [x] [Review][Patch] **High · Start credential containment before waiting for Actions termination** [`docs/release-incident-response.md:148`]. Steps 3–5 put credential containment after paginated reconciliation and terminal-status confirmation. A delayed cancellation or GitHub API outage can leave already-issued keys usable and new exchanges available. Start the credential actions immediately alongside Actions containment. Where one person owns both, issue the immediate controls before polling for either result.
- [x] [Review][Patch] **Medium · Specify how to remove standing actor grants** [`docs/release-incident-response.md:118`]. The unauthorized-actor trigger can involve direct GitHub release access or NuGet ownership independent of workflow dispatch and individual keys. Assign removal or suspension of affected direct grants and specify the separate readback.
- [x] [Review][Patch] **Medium · Paginate the production stop-flag readback** [`docs/release-incident-response.md:145`]. The sample request returns only the first page by default, so a later-page variable can be missed. Use a complete authenticated readback and retain the relevant server timestamps. [GitHub REST API](https://docs.github.com/en/rest/actions/variables#list-environment-variables)
- [x] [Review][Patch] **Medium · Spell out what invalidates the attestation fallback** [`docs/release-incident-response.md:162`]. Clearing the status alone selects `approved-unsupported` in `release.yml:295`. Specify invalidation and independent readback of the effective fallback authorization, including the required fingerprint.
- [x] [Review][Patch] **Medium · Keep the inventory completion gate on product retry** [`docs/release-incident-response.md:293`]. “Finish before recovery/re-enable” can be read as gating `incident_recovery`, whose evidence can record unresolved effects. Make clear that AD-15 evidence preservation can proceed when its own safeguards are met and that unresolved effects block product retry and re-enable.
- [x] [Review][Patch] **Low · Record when acknowledgement occurred** [`docs/release-incident-response.md:48`]. The runbook defines both elapsed targets but only requires an explicit timestamp and elapsed measurement for containment. Record the acknowledgement timestamp and elapsed time from T0 so the 15-minute target can be evaluated.
- [x] [Review][Patch] **Medium · Require a real link in lightweight How-to validation** [`eng/validate-docs.ps1:577`]. Blind Hunter, Edge Case Hunter, Verification Gap Reviewer, and Acceptance Auditor confirmed the link regex accepts image or code-example syntax. The source check returned zero failures with an image as the only reference. Add a negative fixture for non-link Markdown.
- [x] [Review][Patch] **Medium · Verify the runbook is under How-to in the TOC** [`eng/validate-docs.ps1:568`]. The source section can include a sibling YAML item starting with `- items:`. The rendered check accepts a matching anchor anywhere in the TOC. A pinned-DocFX fixture placed the runbook under a sibling group and both checks passed. Validate the navigation parent.
- [x] [Review][Patch] **Medium · Require a visible runbook link in the rendered How-to article** [`eng/validate-docs.ps1:990`]. An anchor under a `hidden` element satisfied the rendered check in a pinned-DocFX fixture whose article had no visible runbook link. Check the article and exclude hidden anchors.
- [x] [Review][Defer] **Medium · Cover digits in authentication help anchors** [`tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs:52`] — deferred: unrelated commit `793b9566` introduced the regex and the November 28 ledger already tracks the gap.

**Rejected**

- Low · Hard-coded synthetic deployment prefix. The rendered helper accepts a root-absolute path with its exact synthetic prefix. Using that as the sole authored index link fails the source check, leaving no ordinary publication regression in this story.
- False · The source check should accept a wildcard DocFX include. The implementation uses the existing explicit content allowlist, and the isolated rendering fixture exercises the output check independently.
- False · The environment precedence wording means responders can rely on a flag change for jobs already holding the old value. Steps 2–3 require checking the repository and relevant environment scopes, and the cached-true branch explicitly requires restriction, cancellation, and credential invalidation. GitHub documents the timing qualification for variable contexts. [GitHub Actions variable precedence](https://docs.github.com/en/actions/reference/workflows-and-actions/variables#configuration-variable-precedence)
- Medium · The tabletop record confirms the general communication procedure without naming the scenario's audience, channel, and next-update time requested in the exercise. The remedy requires a participant receipt and a change to this spec. This review leaves the historical receipt as recorded.

### November 29 patch disposition

The containment procedure starts credential controls alongside Actions controls and
requires both sets of immediate actions before polling, including when one responder
fills both roles. It assigns removal of standing GitHub release and NuGet ownership
grants and requires separate readback. It also requires every page and server timestamp
for the production variable readback, explicit invalidation and verification of the
attestation fallback fingerprint and approval values, and UTC acknowledgement with
elapsed time. AD-15 evidence preservation may proceed under its own prerequisites.
Unresolved external effects block product retry and re-enable.

The lightweight validator uses the pinned DocFX YAML and Markdown parsers to check
the How-to TOC parent and the actual Markdown link. The rendered validator checks
the same TOC parent and a link inside the How-to article with no hidden element in
its ancestry. Regression fixtures exercise a sibling TOC group, image and code
examples, an actual reference link, and hidden anchors and ancestors.

The revised runbook has raw UTF-8/CRLF SHA-256
`056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340`
and Git blob ID `ef130528d2128e8c3ffc833bf7da3e914f4c867d`. The November 28
approval applies to the recorded earlier bytes. Product/Release approval of this
revision is pending. Story 17.2 remains `in-progress` and GOV-I remains `open`.
The existing tabletop receipts and the Story 17.8 triage outcome remain historical
evidence. Real product retry requires separately authorized, independently verified
AD-15 preservation. No release operation or live tabletop mutation was performed.

### Revised runbook approval and verification confirmation — 2026-11-29

This dated receipt supersedes the pending-approval state in the November 29 patch disposition above while preserving all prior receipts, tabletop records, and review history. In response to the explicit approval and verification-review request naming the exact `HEAD` (`7ff569d890afa9ac430981b9acfa115c476cb2f2`) runbook digests and verification results, the user replied **“approve”**. The first UTC clock observation after receipt was **`2026-11-29T07:20:17Z`**; this is an observation bound, not a supplied message-authoring time or fictional incident time.

The designated participant is `jpiquot` in the previously confirmed combined capacities. Before recording this receipt, the primary agent rehashed the unchanged UTF-8/CRLF runbook at `HEAD` (`7ff569d890afa9ac430981b9acfa115c476cb2f2`):

- **Product / Release Owner (`jpiquot`):** Approves the November 29 revised [docs/release-incident-response.md](../../../../../docs/release-incident-response.md) committed in `7ff569d890afa9ac430981b9acfa115c476cb2f2`: raw UTF-8/CRLF SHA-256 **`056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340`** and Git blob ID **`ef130528d2128e8c3ffc833bf7da3e914f4c867d`**. Supersedes the earlier November 28 (`7f052cc6c489e73ae396e9e5fde03a2ef09a6a6651de1a3d3e03f4417d30c30f` / `e08ec3440184fa49c0b8cffe604d83fc5aace645` and `24d1e9b5666b89fe16a9382bce0630b83f25bea2f5c9bae476c284785611476e` / `15b453a464a28a7cd245b5076bfebece3445c094`) and November 17 receipts; any later byte change requires a new digest-bound receipt.
- **Independent verification capacity (`jpiquot`):** Confirms separate review of the `HEAD` (`7ff569d890afa9ac430981b9acfa115c476cb2f2`) verification results below (`eng/validate-docs.ps1` exit 0 with DocFX `2.81.0`, `DocsSiteValidationTests` 88/88 passed, `eng/validate-story-artifacts.py` and `git diff --check` passed) and unchanged limits (combined-role capacity explicit; `.github/workflows/release-incident-preservation.yml` remains absent and routed to Story 17.8 with real product retry forbidden; no live containment, revocation, immutable AD-15 preservation, or wall-clock SLA performance proved; no new containment-critical finding raised).
- **Status and separate gates:** All Story 17.2 tasks and acceptance criteria are now satisfied for Step 4 review. Historical [rel-ai-1-release-evidence-ledger.md](../../../../implementation-artifacts/rel-ai-1-release-evidence-ledger.md) records and NC-35/NC-36 dispositions remain untouched. `G-8`, `GOV-ACCEPT-1`, `GOV-ACCEPT-2`, `REL-AI-1`, and publication authorization remain separate/open; no remote operation or push was performed.

### Review pass 3 — 2026-11-29

All three context-free review layers ran on the Story 17.2 baseline-to-working-tree diff (excluding this spec so `claims_file` went only to Edge Case Hunter): Blind Hunter (12 findings), Edge Case Hunter (7 findings), and Verification Gap Reviewer (2 pre-verified gap findings + 2 other findings). Every finding was checked against prior triage rows and verified against the live codebase before rendering a verdict:

| ID | Finding | Verdict | Evidence and route |
| --- | --- | --- | --- |
| BH3-1 | `Build-DocsSite` never cleans or verifies `docs/_site/toc.json`, the runtime TOC asset loaded by DocFX's `modern` template. | medium | Verified directly in `docs/_site/public/docfx.min.js` (`docfx:tocrel` rewrites to `toc.json` at runtime) and `docs/_site/toc.json`. Route: `patch`. |
| BH3-2 | `Assert-ReleaseIncidentRunbookNavigation` and `Build-DocsSite` accept empty-label links, allow source-vs-rendered `How-to` parent drift, double-report `toc.yml` parse errors, and lack sanitized `try/catch` on `how-to/index.md`. | medium | Verified at `eng/validate-docs.ps1:598-632,989-990`. Grouped with VGO3-1/VGO3-2/ECH3-3. Route: `patch`. |
| BH3-3 | `Assert-FluentContingencyPublication` remains on regex TOC parsing; `Build-DocsSite` omits `build.dest`, non-empty runbook content, UTF-8 load, and `fluent-ui-v5-contingency.html`. | low | Fluent contingency scope is pre-existing outside Story 17.2; checking non-empty `release-incident-response.html` and explicit UTF-8 load in `Build-DocsSite` is a 2-line direct cleanup while patching `Build-DocsSite`. Route: `patch`. |
| BH3-4 | `Import-DocFxAssembly` repeats `dotnet nuget locals`, manifest parsing, and recursive scans on every call. | low | Once `Assert-ReleaseIncidentRunbookNavigation` removes its DocFX tool dependency (VGO3-1/VGO3-2), `Import-DocFxAssembly` runs at most once per normal full docs build and zero times in `-SkipDocFx`. Reject `low` (adding cache state adds unnecessary complexity). |
| BH3-5 | `DocsSiteValidationTests.cs` omits negative tests for YAML parse error, missing `HtmlAgilityPack.dll`, dangling links with stale page, named sibling TOC parent, and `<template>`/`<noscript>` ancestors. | medium | Verified directly at `DocsSiteValidationTests.cs:547-624,760-855`. Grouped with VG3-1. Route: `patch`. |
| BH3-6 | `AuthenticationGuideCoversEveryValidatorHelpAnchor` uses narrow regexes skipping digits, punctuation, or `###` headings. | medium | carried — logged in BH2-10 / ECH-4 and 2026-11-29 Review Findings (`DocsSiteValidationTests.cs:52-61` unchanged, pre-existing in `793b9566`). Route: `defer` (already recorded in `../../../deferred-work.md`). |
| BH3-7 | `docs/release-incident-response.md` omits inspection/lockdown of `production` environment protection rules and Actions secrets during containment. | low | Secrets claim is false (`release.yml`, `release-publish.yml`, and `release-evidence.yml` reference zero `secrets.*`); during containment, workflows are disabled, NuGet policy is removed, and compromised actor grants are removed while `production` environment protection is preserved (line 276) and re-enable remains gated by G-8/remediation. Reject `low` (no active bypass; avoids needless runbook expansion/re-approval). |
| BH3-8 | `docs/release-incident-response.md` omits org-level Actions variable URLs, run-listing URLs, and extra `gh api` snippets for repo/org variables in Step 6. | low | Steps 3, 4, and 6 already mandate checking/removing overrides across repo/env/org scopes, paginating all runs, and reading back all flag and fallback controls. Reject `low` (cosmetic completeness). |
| BH3-9 | `docs/release-incident-response.md` lacks explicit NuGet/GitHub inventory API URLs and leaves the forbidden legacy recovery selector unnamed. | low | Inventory already forbids `dotnet restore`/install and specifies required artifacts; legacy selector use is already forbidden. Reject `low` (cosmetic completeness). |
| BH3-10 | `docs/release-incident-response.md` has `reviewed: 2026-11-22`, Linux-only `sha256sum`, and unlinked `NC-35/NC-36`. | low | `reviewed: 2026-11-22` passes validation, `sha256sum` matches the repo toolchain, and `NC-35/NC-36` is a historical label. Reject `low` (cosmetic; preserves approved runbook digest). |
| BH3-11 | `../../../archive-v6/epic-17-context.md` retains stale 2026-11-16 halt state and drops governance IDs/classes and dependency mappings. | medium | carried — logged in BH2-11 (`../../../archive-v6/epic-17-context.md` agent-context cache file). Route: `defer` (already recorded in `../../../deferred-work.md`). |
| BH3-12 | `../../../archive-v6/sprint-status.yaml` points `GOV-I` evidence to superseded `#november-29-patch-disposition`, uses non-ISO `# last_updated:`, and truncates `15-6-...receipt`. | medium | `15-6-...receipt` is false as a Story 17.2 change (from unrelated commit `0873b5fd`); `17-2`/`GOV-I` lag and `# last_updated:` format are true (grouped with ECH3-7). Route: `patch` at Step 5 finalization. |
| ECH3-1 | `eng/validate-docs.ps1:604-609`: YAML sequence in `toc.yml` `name` or `href` triggers PowerShell array filtering on `-cne`/`-ceq`. | medium | Verified directly in `Assert-ReleaseIncidentRunbookNavigation`. Resolved by replacing YamlDotNet check with scalar pure-PowerShell TOC parsing (grouped with VGO3-1/VGO3-2). Route: `patch`. |
| ECH3-2 | `eng/validate-docs.ps1:570-573`: JSON array in `docfx.json` `src`, `dest`, or nested `files` triggers PowerShell array filtering. | low | Verified directly; direct `-is [string]` guard applied to both runbook and Fluent `docfx.json` checks. Route: `patch`. |
| ECH3-3 | `eng/validate-docs.ps1:606-609,627-629,989-990`: TOC entry without `name` or Markdown link with empty label passes both validators. | medium | Verified directly (grouped with BH3-2). Route: `patch`. |
| ECH3-4 | `eng/validate-docs.ps1:625-629`: Markdown link inside HTML `hidden`, `template`, or `noscript` block passes `-SkipDocFx` validation. | medium | Verified directly; closed by stripping hidden/`template`/`noscript` HTML blocks before Markdown link matching in `Assert-ReleaseIncidentRunbookNavigation`. Route: `patch`. |
| ECH3-5 | `eng/validate-docs.ps1:500-507`: Relative `NUGET_PACKAGES` path resolves against current directory instead of `$Root` in `Import-DocFxAssembly`. | low | Verified directly; 1-line `[System.IO.Path]::GetFullPath($packageRoot, $Root)` fix applied. Route: `patch`. |
| ECH3-6 | `DocsSiteValidationTests.cs:52-61`: Validator help anchor or H2 heading with digits/punctuation is skipped by regex. | medium | carried — logged in BH2-10 / ECH-4 (`DocsSiteValidationTests.cs:52-61` unchanged). Route: `defer` (already recorded in `../../../deferred-work.md`). |
| ECH3-7 | `sprint-status.yaml:286,1282-1283` (`claim`): keeps `17-2` `in-progress` and `GOV-I` `open` pointing to pending `#november-29-patch-disposition` after `2026-11-29T07:20:17Z` approval. | medium | Verified TRUE (grouped with BH3-12). Route: `patch` at Step 5 finalization. |
| VG3-1 | Pre-verified gap: malformed and duplicate-key `docs/toc.yml` handling in `Assert-ReleaseIncidentRunbookNavigation` has no test. | medium | Pre-verified gap (disposition `patch`, grouped with BH3-5). Added `RunbookMalformedToc` and `RunbookDuplicateKeyToc` regression tests with exact sanitized path-free diagnostics. Route: `patch`. |
| VG3-2 | Pre-verified gap: `eng/validate-docs.ps1:1358` wiring to `Build-DocsSite` is not exercised on a failing site build without `-SkipDocFx`. | medium | carried — logged in VG2-3 (disposition `defer`). Route: `defer` (already recorded in `../../../deferred-work.md`). |
| VGO3-1 | `Assert-ReleaseIncidentRunbookNavigation` unconditionally loading `YamlDotNet.dll`/`Markdig.dll` under `-SkipDocFx` breaks two existing `MigrationCommandTests` publication tests locally (`.config/dotnet-tools.json` not copied). | high | Verified directly: both `MigrationCommandTests` failed 2/2 on `HEAD` `7ff569d8` with `"Pinned DocFX navigation parsers are unavailable..."`. Grouped with VGO3-2. Route: `patch`. |
| VGO3-2 | `.github/workflows/ci.yml` runs `Hexalith.FrontComposer.Cli.Tests` via `domain-ci.yml` without `dotnet tool restore`, so unconditional DocFX tool-cache loading under `-SkipDocFx` breaks `ci.yml` on clean runners even if `.config/dotnet-tools.json` were copied. | high | Verified directly at `.github/workflows/ci.yml:25-41`. Fixed at root cause by replacing `YamlDotNet.dll`/`Markdig.dll` loading in `Assert-ReleaseIncidentRunbookNavigation` with pure-PowerShell validation, verified by running both `MigrationCommandTests` with an empty `NUGET_PACKAGES` cache (2/2 passed). Route: `patch`. |

All surviving patch groups are applied and verified without modifying `docs/release-incident-response.md`; its 2026-11-29T07:20:17Z owner digest approval (`056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340` / Git blob `ef130528d2128e8c3ffc833bf7da3e914f4c867d`) remains intact. No `intent_gap`, `bad_spec`, or new `defer` entries arose.

## Verification

- Run the existing `eng/validate-docs.ps1` gate, including DocFX; confirm the generated runbook page and navigation. Use a disposable repository copy beneath `run-with-temp`; retain useful logs outside its scratch directory.
- Run `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py --project-root .` and `git diff --check`.
- Manually trace each acceptance criterion through the runbook and actual tabletop record. Validate links, redaction, digest-bound approvals and unresolved findings. No new prose-mirroring tests.
- Investigation at source `66250f89230e1b261b51ce873c83d96176a9d325`: authenticated GitHub variable read returned literal `false`, updated `2026-11-16T21:30:25Z`; server Date `2026-11-17T00:04:15Z`. This later observation does not prove credential revocation, complete containment, or permission to publish; the 2026-11-16 `true` observation remains historical.

### Executed checks — 2026-11-17

- `run-with-temp bash artifacts/verification/story-17-2/verify-docs.sh`: disposable shared-object clone of baseline `66250f89230e1b261b51ce873c83d96176a9d325`, overlaid with the implementation. Only directly declared Builds and Platform checkouts were materialized; no nested submodule was initialized. The job ran `dotnet tool restore` and the unchanged full invocation `pwsh -NoProfile -File eng/validate-docs.ps1`, without skip switches or weakened audits. The existing Release solution build completed, all **8** documentation snippets passed, and DocFX **2.81.0** metadata/build completed with SDK **11.0.100**.
- The full documentation gate **exited 1**, with exactly two pre-existing blockers: `docs/fluent-ui-v5-contingency.md` lists both `Microsoft.FluentUI.AspNetCore.Components` and `.Icons` at **5.0.1**, while the root HEAD-selected Builds catalog at `66fc4855a6d3746fbfc8ad02db27d4ecd44dd8c9` selects **5.1.0** for both. The contingency page and Builds gitlink were not changed by this story. Exact gate output is retained in `artifacts/verification/story-17-2/validate-docs.log`; its existing evidence manifest is retained as `validation-manifest.json` in that directory. This blocker is reported, not suppressed or repaired through an unrelated dependency/documentation change.
- Independently inspected the generated `release-incident-response.html` (27,540 bytes), root TOC link `href="release-incident-response.html"`, and How-to index link `href="../release-incident-response.html"`. The rendered title and complete operator content are present. Copies are retained in the same ignored verification directory; these local generated files are verification material, not immutable release evidence or a deployed-site claim.
- After adding the new page to the validator's existing manifest `inputRoots`, ran the narrower final-source content invocation in another disposable clone: `run-with-temp bash artifacts/verification/story-17-2/verify-content.sh`, executing `pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`. It **exited 1 with the same two contingency blockers only**. Its `content-validation-manifest.json` includes `docs/release-incident-response.md`; the runbook, DocFX configuration and navigation bytes are unchanged from the full rendered check. No new runbook content/frontmatter/redaction failure was reported.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py --project-root .`: **passed**, `Story artifact validation passed.` Log: `artifacts/verification/story-17-2/validate-story-artifacts.log`.
- `git diff --check`: **passed**. Confirmed UTF-8/CRLF runbook bytes, all **8/8** current package IDs, official-documentation links, site inclusions and exact raw-file SHA-256 `303fc2b614be85dae00664f0aa92b68ebd5cf6419d5e41b739f5dbef5090c04e`. Both disposable jobs and their children finished; useful logs/rendered outputs were retained outside scratch.

### Acceptance trace and limits

| Criterion | Runbook/record evidence | Result |
| --- | --- | --- |
| Trigger-to-response owners, acknowledgement/containment targets, escalation, evidence, credentials, effects, recovery and communication | Runbook sections “Recognize and acknowledge”, “Stop publication and remove authority”, “Preserve original identities and bytes”, “Inventory external effects”, and “Communicate and recover”. | Implemented; prospective targets are owner-approved. Exact-byte runbook approval and tabletop decisions are recorded in the actual owner receipt; live response-time performance is not claimed. |
| Cached-true / issued credential containment without candidate execution | Explicit cached-true branch, separate job/authority invalidation and independent confirmation; synthetic T+05 inject. | Procedure implemented; participant confirmed containment decisions and separate review of verification results/limits in the actual owner receipt. |
| Missing immutable preservation or critical findings forbid retry | Explicit current missing-workflow/service-unavailable branches, AD-15 slot/namespace/immutability/prior-recovery requirements and recovery conjunction; T+20/T+60 injects. | Safe hold procedure implemented; no real preservation capability/result claimed. Participant accepted the recovery hold and bounded triage follow-up; no real preservation result is claimed. |
| Dated human tabletop with truthful timestamps, decisions, gaps, owners, deadlines and approvals | This spec's single tabletop record distinguishes preparation UTC, scenario offsets, real prior owner decisions and the prepared receipt rows followed by dated actual owner responses and the final revised-runbook approval. | Met by the actual tabletop receipt and final replacement-digest approval receipt. Review fixes and focused verification are complete; G-8 and every publication gate remain independent. |


### Primary-agent verification and pending participation

The primary agent read the baseline-to-working-tree diff, including both untracked new files, and independently checked the retained rendered page/TOC/How-to links and the unchanged runbook digest. The per-story artifact check initially identified the missing File List; the list is now present and that exact command passes. Global artifact validation and `git diff --check` also pass. No new DocFX/source change followed the full and narrow documentation runs.

Two synthetic tabletop decision prompts and a separate exact-byte runbook approval/verification prompt were issued to the owner in this session. At the implementation handoff, responses remained pending; the earlier spec approval and role assignment were not converted into tabletop or runbook-approval receipts. The later actual owner receipt above supplies the missing decisions and exact-digest approval before the review transition. There is no new CI run link because no workflow was dispatched or remote operation performed.



### Final verification after review patches — 2026-11-17

- `run-with-temp bash artifacts/verification/story-17-2/verify-docs-post-review.sh` repeated the full existing docs invocation in a fresh disposable clone, including the final changed test source in its overlay. Release build, all **8** documentation snippets and DocFX metadata/build completed. The final page and both navigation links were independently inspected, including the corrected immediate-classification text and minimum/full-scope inventory wording.
- The overall gate again **exited 1 with the same two unchanged Fluent contingency catalog-version errors only**. No new runbook or test-source failure was reported. Final logs, rendered outputs and the existing validation manifest are retained under `artifacts/verification/story-17-2/post-review/`. This records the known blocker; no check was suppressed and no unrelated page/catalog was changed.
- Focused executable metadata tests: **2 passed, 0 failed, 0 skipped, 0 not run**; disposable Debug build **0 warnings / 0 errors**. Source-only XML documentation was then included in the successful final full build. Runbook raw SHA-256 remains `24814b2f4a13b76b2c88e3ae72dfcd22b52abb09b0ba5b496683bd7fe0c69d5c`; Git-normalized blob ID read directly from Git is `a0de1e2cdacfc205ef7047692dd07ff6984281c7`.
- Primary-agent verification confirmed all six patch entries are resolved. BH-1 is rejected on the explicit claims-separation rule; Edge Case Hunter reported no finding; BH-7 remains the required agent-context deferral. No reviewer finding is silently dropped. Replacement runbook approval is the remaining current acceptance receipt; the tabletop task stays unchecked until it arrives.



### Completion gates — 2026-11-17

After the actual replacement approval, targeted and repository-wide `eng/validate-story-artifacts.py` checks both printed `Story artifact validation passed.` and `git diff --check` passed. The owning repository's lockfile-pinned and installed commitlint CLI **21.2.4** validated the exact completion message with **0 problems / 0 warnings**; successful output is retained in `artifacts/verification/story-17-2/post-review/commitlint.log`. Root-declared submodule working trees are clean and selected HEADs have no unpublished current-HEAD work; unrelated historical side branches are preserved. The workflow's final local commit contains only this story's remaining four paths; no push is part of completion.


### Verification on current main — 2026-11-22

At FrontComposer `6d90c6154d2ca6155eeae17a3f280dc22ff9560b`, a clean checkout using the submodule revisions committed by FrontComposer passed `pwsh -NoProfile -File eng/validate-docs.ps1`. All eight snippets compiled. DocFX 2.81.0 rendered the runbook, and the generated table of contents and How-to index both linked to it. The two Fluent catalog errors recorded on November 17 did not recur.

Both focused xUnit tests passed, including the negative case that removes the runbook's `reviewed` field. The repository-wide story-artifact check and the commit-scope check for the original Story 17.2 completion commit `eae2cccfce573837bf238d195c0bf75267a577f5` also passed. The checked-out runbook's SHA-256 matched the final approval receipt (`24814b2f4a13b76b2c88e3ae72dfcd22b52abb09b0ba5b496683bd7fe0c69d5c`). Story 17.2 and GOV-I remain in sprint review.

### Verification of the review patches — 2026-11-22

- A disposable checkout of `6d90c6154d2ca6155eeae17a3f280dc22ff9560b` used the root-selected dependency commits and the revised story sources. The original and revised PowerShell file-selection functions returned the same 148 Markdown paths.
- `pwsh -NoProfile -File eng/validate-docs.ps1` passed with all eight snippets and zero blocking failures. DocFX 2.81.0 generated the revised runbook. Both `toc.html` and `how-to/index.html` linked to it, as independently checked against the generated files. The runbook used for this build matched the proposed SHA-256 in the patch disposition.
- The Release build of the SourceTools test project passed with zero warnings and errors. The first build had identified xUnit1030 in the new fixture. After removing the disallowed await configuration, all **71** cases in `DocsSiteValidationTests` passed, with zero skipped or not run. The four new real DocFX fixtures covered successful publication, removing each navigation link independently, and removing the page with stale HTML pre-seeded from a prior build.

### Verification on HEAD — 2026-11-28

- At FrontComposer `HEAD` `0e9912939cfe69c228d486725ebc23c830d657b5` (containing Story 17.2 commits `b23b4cb9`, `eae2cccf`, and `9d1e4f4939b5991bd754b781fd0130f40c0736e0`), `run-with-temp dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release` succeeded with **0 warnings / 0 errors**.
- Direct xUnit v3 execution of `DocsSiteValidationTests` passed **72/72** tests (**0 failed, 0 skipped, 0 not run**), including the negative metadata test and the four real DocFX page/navigation link tests (`none`, `toc`, `index`, `page`).
- In a disposable clone of `HEAD` with direct root-declared `references/Hexalith.Builds` and `references/Hexalith.Platform` (no nested submodules initialized), `dotnet tool restore` (DocFX `2.81.0`) and `pwsh -NoProfile -File eng/validate-docs.ps1` (no skip switches) exited **0 (`Docs validation passed.`)**, generating `docs/_site/release-incident-response.html` (35,828 bytes) with verified links in `docs/_site/toc.html` and `docs/_site/how-to/index.html`.
- Rehashed `docs/release-incident-response.md` at `2026-11-28T07:29:30Z`: raw UTF-8/CRLF SHA-256 `24d1e9b5666b89fe16a9382bce0630b83f25bea2f5c9bae476c284785611476e`, Git blob ID `15b453a464a28a7cd245b5076bfebece3445c094` (identical at both `9d1e4f4939b5991bd754b781fd0130f40c0736e0` and `HEAD`). Confirmed `.github/workflows/release-incident-preservation.yml` remains absent.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py --project-root .` and `git diff --check` passed after recording the November 28 receipt.

### Verification after review pass 2 patches — 2026-11-28

- Applied all review pass 2 patches across `docs/release-incident-response.md` (BH2-1 `production` environment-variable override + `NUGET_USER`/`RELEASE_ATTESTATION_FALLBACK_*` checks, BH2-2 `release-publish.yml` disable + `prepare-candidate` pending-deployment note, BH2-4/BH2-5 wording & blob-ID alignment), `eng/validate-docs.ps1` (explicit `$Root` parameter + `$version.ToLowerInvariant()` in `Import-DocFxAssembly`, sanitized `try/catch` around `HtmlAgilityPack.dll` in `Build-DocsSite`, unconditional `Assert-ReleaseIncidentRunbookPublication` even under `-SkipDocFx`), and `DocsSiteValidationTests.cs` (`stale-toc`, `stale-index`, `root-absolute-index`, tightened `RunbookMissingMetadata`, `Match` runbook `inputRoots`, and 5-case `-SkipDocFx` runbook wiring theory).
- In a clean disposable clone of `HEAD` (`0e9912939cfe69c228d486725ebc23c830d657b5`) with only direct root-declared `references/Hexalith.Builds` (`bf8a28b4bbcec619e8d9764d335f786f2bafb69e`) and `references/Hexalith.Platform` (`3bcac63c6fe20b46687b6e0bb7a333ea8c66fb4d`) checked out from local `.git/modules/*` (no nested submodules initialized) and the 5 patched working files overlaid:
  - `dotnet tool restore` restored DocFX `2.81.0`.
  - `pwsh -NoProfile -File eng/validate-docs.ps1` (no skip flags) exited **0 (`Docs validation passed.`)**, rendering `docs/_site/release-incident-response.html` (37,975 bytes) with verified links at `docs/_site/toc.html:33` and `docs/_site/how-to/index.html:80`.
  - `dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release` succeeded with **0 warnings / 0 errors**.
  - Direct xUnit v3 execution of `DocsSiteValidationTests` passed **80/80** tests (**0 errors, 0 failed, 0 skipped, 0 not run**).
- Patched `docs/release-incident-response.md` identity (UTF-8, CRLF verified with 0 LF-only lines):
  - Raw-file SHA-256: `7f052cc6c489e73ae396e9e5fde03a2ef09a6a6651de1a3d3e03f4417d30c30f`
  - Git blob ID (`git hash-object docs/release-incident-response.md`): `e08ec3440184fa49c0b8cffe604d83fc5aace645`
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py --project-root .` and `git diff --check` passed. Replacement digest approval for `7f052cc6...` / `e08ec344...` is pending before finalizing `sprint-status.yaml` (`17-2` and `GOV-I`).


### Verification after the November 29 patches

- In a disposable checkout of `0b7925e899b340929ba8a03373756b327770d0e2`
  with only the root-declared Builds and Platform checkouts and the three
  implementation files overlaid, `dotnet tool restore` and
  `pwsh -NoProfile -File eng/validate-docs.ps1` passed. SDK `11.0.100` and
  DocFX `2.81.0` compiled all eight snippets and generated the runbook
  (40,354 bytes), with both How-to links inspected in the generated HTML.
- The SourceTools test project Release build passed with zero warnings and
  errors. Direct xUnit v3 execution with
  `-class Hexalith.FrontComposer.SourceTools.Tests.Docs.DocsSiteValidationTests`
  passed 88 tests, with zero errors, failures, skips or tests left unrun.
- Repository-wide story artifact validation and `git diff --check` passed.
  The story File List check passed with the paths from the six historical
  Story 17.2 commits and the current patch. This scopes the check to the story
  because the original baseline-to-main range contains unrelated changes.
- Logs, the validation manifest and generated navigation are retained under
  `artifacts/verification/story-17-2/november-29/`. These local checks verify
  the revised runbook and site. The November 29 patch disposition records
  the pending exact-byte approval and the open Story 17.8 prerequisite.

### Verification on HEAD — 2026-11-29

- Directly on committed `HEAD` `7ff569d890afa9ac430981b9acfa115c476cb2f2` in a clean disposable clone under `run-with-temp` with only direct root-declared `references/Hexalith.Builds` and `references/Hexalith.Platform` (no nested submodules initialized), `dotnet tool restore` (DocFX `2.81.0`) and `pwsh -NoProfile -File eng/validate-docs.ps1` (no skip switches) exited **0 (`Docs validation passed.`)**, generating `docs/_site/release-incident-response.html` (40,354 bytes), `docs/_site/toc.html` (6,421 bytes), and `docs/_site/how-to/index.html` (3,986 bytes).
- `dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --nologo` succeeded with **0 warnings / 0 errors**, and direct xUnit v3 execution of `DocsSiteValidationTests` passed **88/88** tests (**0 errors, 0 failed, 0 skipped, 0 not run**).
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py --project-root .` and `git diff --check` passed; confirmed `.github/workflows/release-incident-preservation.yml` remains absent and `../../../../implementation-artifacts/rel-ai-1-release-evidence-ledger.md` remains untouched.
- Rehashed `docs/release-incident-response.md` at `2026-11-29T07:20:17Z`: UTF-8/CRLF (34,916 bytes, 0 LF-only lines), raw SHA-256 `056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340`, Git blob ID `ef130528d2128e8c3ffc833bf7da3e914f4c867d`.

### Verification after review pass 3 patches — 2026-11-29

- Applied surgical patches to `eng/validate-docs.ps1` (pure-PowerShell `Assert-ReleaseIncidentRunbookNavigation` removing the `-SkipDocFx` DocFX tool-cache dependency, `toc.json` cleanup/verification + non-empty HTML + explicit UTF-8 + visible non-empty anchor labels in `Build-DocsSite`, `-is [string]` guards for `docfx.json` `files`/`src`/`dest`, and `$Root`-relative `NUGET_PACKAGES` resolution in `Import-DocFxAssembly`) and `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs` (updated `EmptyDocfxCache` and added negative cases for malformed/duplicate-key `toc.yml`, named sibling TOC parent, empty TOC/link labels, hidden HTML block under `-SkipDocFx`, array-valued `docfx.json` `src`, `toc.json`, dangling links, `<template>`/`<noscript>` ancestors, and sanitized missing `HtmlAgilityPack.dll`).
- `docs/release-incident-response.md` remained untouched: raw UTF-8/CRLF SHA-256 `056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340`, Git blob ID `ef130528d2128e8c3ffc833bf7da3e914f4c867d`.
- In a clean disposable clone of `HEAD` (`7ff569d890afa9ac430981b9acfa115c476cb2f2`) with only direct root-declared `references/Hexalith.Builds` and `references/Hexalith.Platform` (no nested submodules initialized) and the patched files overlaid, `dotnet tool restore` (DocFX `2.81.0`) and `pwsh -NoProfile -File eng/validate-docs.ps1` (no skip flags) exited **0 (`Docs validation passed.`)**, generating and verifying `docs/_site/release-incident-response.html` (40,354 bytes), `docs/_site/toc.html` (6,421 bytes), `docs/_site/toc.json` (3,065 bytes), and `docs/_site/how-to/index.html` (3,986 bytes).
- `Hexalith.FrontComposer.SourceTools.Tests` Release build succeeded with **0 warnings / 0 errors**, and direct xUnit v3 execution of `DocsSiteValidationTests` passed **100/100** tests (**0 errors, 0 failed, 0 skipped, 0 not run**).
- `Hexalith.FrontComposer.Cli.Tests` Release build succeeded with **0 warnings / 0 errors**, and direct xUnit v3 execution of `MigrationPublicationCommandRejectsCatalogOnlyMismatchInAnIsolatedCopy` and `MigrationPublicationCommandRejectsGuideMissingFromTocInAnIsolatedCopy` under an empty `NUGET_PACKAGES` directory passed **2/2** tests (**0 errors, 0 failed, 0 skipped, 0 not run**), proving `ci.yml` independence from `dotnet tool restore` without modifying `MigrationCommandTests.cs`.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py --project-root .` and `git diff --check` passed.

## v7 board reconciliation — 2026-12-05

**Decision:** Keep Story 17.2 in review. The runbook approval and tabletop evidence are present. Strict story-artifact validation against current `HEAD` failed on commit attribution and migrated File List provenance.

- **Runbook:** The [November 29 approval and verification receipt](#revised-runbook-approval-and-verification-confirmation--2026-11-29) records `jpiquot`'s approval in the Product/Release Owner capacity and separate verification review by the same named person, first observed at `2026-11-29T07:20:17Z`. The runbook at `HEAD` `43580b58d8c553fded6b60f8c55d6bb101714db3` and at the approved commit `7ff569d890afa9ac430981b9acfa115c476cb2f2` resolves to the same Git blob, `ef130528d2128e8c3ffc833bf7da3e914f4c867d`. The current checkout's raw UTF-8/CRLF SHA-256 also matches: `056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340`.
- **Tabletop:** The [November 17 participant receipt](#actual-owner-tabletop-and-runbook-approval-receipt--2026-11-17) covers simulated partial publication and possible credential exposure, cached-true containment, unavailable preservation, and refusal to retry or re-enable. The prospective 15/60-minute targets were exercised as decisions, not measured in a live incident. No unresolved containment-critical finding is recorded. The [November 29 follow-up verification](#verification-after-review-pass-3-patches--2026-11-29) records passing DocFX validation, 100/100 docs tests and 2/2 clean-cache CLI migration tests without changing the approved runbook.
- **Missing closure evidence — FrontComposer repository maintainer, with the BMad story-artifact validator maintainer for any migration handling:** The strict check below exited 1. Five Story 17.2 commits (`b23b4cb9`, `eae2cccf`, `36b17753`, `ad278791`, `0b7925e8`) touch pre-migration paths for the spec, sprint tracker, epic context or deferral ledger that the current plan's File List does not recognize. Twelve nonmatching commits touch listed paths and are unmapped: runbook/review changes `9d1e4f49`, `7ff569d8`, `fc0bdb93`, migration `5c174053`, and overlapping docs/test changes `be9b965a`, `ed60b984`, `793b9566`, `d5ee9fae`, `7cd673a1`, `8758f064`, `8d70061f`, `210277a6`. Reconcile the historical-to-live paths and correctly attribute the delivery, migration and overlapping changes without rewriting history or claiming unrelated changes. The first run also flagged ten pre-existing submodule paths. The rerun after documenting them as unrelated still exited 1 with the 17 commit-attribution failures above and no workspace failure.
- **Next review — Product Owner:** Rerun strict validation after the maintainers reconcile attribution and close this v7 story only when it passes. The passing repository-wide artifact check verifies ticket-store integrity and does not replace the strict check.
- **Separate and open:** Story 17.8 owns implementation and independent verification of AD-15 incident preservation. The Release Owner already triaged that gap but real product retry remains forbidden pending verified immutable preservation. This board decision leaves the GOV-I gate record, G-8, and publication authorization unchanged. The archived v6 tracker remains historical.

```bash
run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 eng/validate-story-artifacts.py \
  --story _bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md \
  --candidate HEAD --json
```

### Strict history resolution receipt — 2026-12-05

The recorded strict check passed at `43580b58d8c553fded6b60f8c55d6bb101714db3`
against the actual workspace. Eight pinned delivery and review commits are
`historical-owned`. The migration and eight overlaps are `historical-overlap`
and contribute no ownership. The original failure above is preserved. The
validator blocker is cleared, and Story 17.2 remains in review for the Product
Owner. The [maintenance record](../../../plan-17-2-strict-history-maintenance.md)
records the checks, exact workspace scope, and handoff.

### Product Owner strict validation rerun — 2026-12-06

**Decision:** Keep the release incident runbook story in review. The strict command
above exited **1** against `HEAD` `dda213460f69b4e3b7e707918ec99979bf50e96b`
with a clean worktree. The November 29 runbook approval and November 17 tabletop
remain valid. The runbook Git blob at `HEAD` is still the approved
`ef130528d2128e8c3ffc833bf7da3e914f4c867d`.

**Sole remaining blocker:** `90bd0f62c12412184299abade0dd91f18d8301fb` (`fix: story 17.2`)
is an `interleaved` story commit. Its subject matches Story 17.2, and the live
plan is its only owned path. The validator reports these 13 committed paths as
unowned:

- `_bmad-output/initiative-frontcomposer/plan-17-2-strict-history-maintenance.md`
- `docs/reference/story-artifact-validation.md`
- `eng/tests/test_validate_story_artifacts.py`
- `eng/validate-story-artifacts.py`
- `references/Hexalith.AI.Tools`
- `references/Hexalith.CiCd`
- `references/Hexalith.Commons`
- `references/Hexalith.EventStore`
- `references/Hexalith.Memories`
- `references/Hexalith.Parties`
- `references/Hexalith.Platform`
- `references/Hexalith.PolymorphicSerializations`
- `references/Hexalith.Tenants`

The historical repair still accounts for eight `historical-owned` and nine
`historical-overlap` rows. The eight owned rows cover all ten File List entries.
The migration retains all 1,163 raw paths and contributes no ownership. The documented
unrelated workspace paths do not authorize changes already committed in
`90bd0f62`. The full local report is at
`artifacts/verification/story-17-2/strict-head-dda21346.json`.

**Next review:** The FrontComposer and story-artifact validator maintainers must
resolve the committed attribution without granting ownership to out-of-scope
paths. Rerun the same strict command against then-current `HEAD` before closing
the story. Story 17.8, GOV-I, G-8 and publication authorization are unchanged.

### Product Owner closure receipt — 2026-12-06

Sofia accepted Story 17.2 (Publish and Exercise the Release Incident Runbook) and
marked it done on the live v7 board. The recorded strict command above exited
**0** with no failures against candidate `d2759330c1032d58f17adc87c8a4194c0fa99a66`.
The exact bookkeeping commit is visible with all 14 paths and contributes no
story ownership. The eight historically owned commits still account for the
ten File List entries. The local rerun report is at
`artifacts/verification/story-17-2/bookkeeping-authorization/sofia-strict-head.json`.

The November 29 exact-byte runbook approval and verification match the runbook
at that candidate. The November 17 tabletop covers cached-true containment and
the hold on retry without immutable preservation. No unresolved
containment-critical finding blocks this story.

This closes Story 17.2 only. Story 17.8 (AD-15 incident preservation), GOV-I,
G-8, and publication authorization are unchanged. Real product retry remains
forbidden pending independently verified immutable preservation.

### Documented Unrelated Workspace State

- `references/Hexalith.AI.Tools` - Pre-existing submodule change outside Story 17.2.
- `references/Hexalith.Builds` - Pre-existing submodule change outside Story 17.2.
- `references/Hexalith.CiCd` - Pre-existing submodule change outside Story 17.2.
- `references/Hexalith.Commons` - Pre-existing submodule change outside Story 17.2.
- `references/Hexalith.EventStore` - Pre-existing submodule change outside Story 17.2.
- `references/Hexalith.Memories` - Pre-existing submodule change outside Story 17.2.
- `references/Hexalith.Parties` - Pre-existing submodule change outside Story 17.2.
- `references/Hexalith.Platform` - Pre-existing submodule change outside Story 17.2.
- `references/Hexalith.PolymorphicSerializations` - Pre-existing submodule change outside Story 17.2.
- `references/Hexalith.Tenants` - Pre-existing submodule change outside Story 17.2.

The following exact paths are validator maintenance in this workspace, not Story 17.2 delivery.

- `eng/validate-story-artifacts.py` - Strict history attribution maintenance outside Story 17.2.
- `eng/tests/test_validate_story_artifacts.py` - Regression tests for strict history attribution maintenance.
- `docs/reference/story-artifact-validation.md` - Validator reference for strict history attribution maintenance.
- `_bmad-output/initiative-frontcomposer/plan-17-2-strict-history-maintenance.md` - Separate maintenance plan and verification record.

## File List

- `docs/release-incident-response.md` — canonical operator runbook and tabletop procedure.
- `docs/docfx.json` — includes the runbook in the documentation build.
- `docs/toc.yml` — adds the runbook under How-to navigation.
- `docs/how-to/index.md` — links the incident response guide.
- `eng/validate-docs.ps1` — selects the page for existing validation and input tracking.
- `_bmad-output/initiative-frontcomposer/tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md` — approved intent, implementation, verification and actual/pending tabletop receipts.
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml` — records the review-ready story and GOV-I final approval evidence reference.
- `_bmad-output/initiative-frontcomposer/archive-v6/epic-17-context.md` — refreshes stale planning context before this story's implementation.

- `_bmad-output/initiative-frontcomposer/deferred-work.md` — records the review-routed agent-context follow-up without modifying existing entries.

- `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs` — adds executable missing-runbook-metadata regression and generic root-page metadata coverage.


## Migration provenance

[Original source at the migration checkpoint](https://github.com/Hexalith/Hexalith.FrontComposer/blob/26e62843352389622b9633a6a79d7fbfcb9ccbfd/_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md).

**Traces:** R6. These v7 IDs reference the epic requirements traced from the v6 source.

Legacy build record reports done; the contemporaneous tracker reports review. Exact-runbook approval was preserved and is not closure of Story 17.8, GOV-I, or G-8.

## Original v6 story requirements

As a Release Owner,
I want an approved incident runbook exercised through a focused tabletop,
So that partial publication or credential exposure can be contained without destroying evidence.

**Acceptance Criteria:**

**Given** a suspected credential exposure, unauthorized capability, package mismatch, or partial publication
**When** the runbook is followed
**Then** it assigns acknowledgement and containment targets plus stop/revoke, evidence preservation, external-effect inventory, credential rotation when plausible, recovery, communication, and re-enable actions
**And** it prefers unlisting and a new corrected version over rewriting an existing release.

**Given** the deny-only emergency stop and protected publisher controls
**When** containment begins
**Then** the authoritative stop mechanism is identified and publication authority is removed without executing candidate code
**And** immutable candidate, run, manifest, handoff, asset, and ledger evidence is preserved.

**Given** a dated tabletop scenario
**When** Release, Security, and the required operational participants execute it
**Then** one support-safe record captures timestamps, decisions, observed gaps, owners, and bounded follow-up items
**And** unresolved containment-critical findings keep GOV-I open.

**Given** existing incident, ledger, and release artifacts can record the exercise
**When** the tabletop result is retained
**Then** those mechanisms are referenced rather than wrapped in a second evidence system
**And** no live publication, real credential exposure, or package mutation is required.

**External dependency — [X · EXT-BUILDS-1]:** The Hexalith.Builds owner and Release Owner must publish and accept one immutable Builds actions revision in the approved AD-16 lineage supporting FrontComposer's split `release.yml` builder and same-repository `release-publish.yml` protected publisher (AD-19). FrontComposer may reconcile sources and perform other unblocked work, but Story 17.3 and caller activation remain blocked until this external actions revision and its owner acceptance exist.

**2026-11-19 credential design.** Story 17.3 targets FrontComposer's `release.yml` read-only builder and same-repository `release-publish.yml` protected publisher invoking the owner-accepted pinned Builds actions (`EXT-BUILDS-1`), with the same delayed activation, two-role boundary, and rollback proof. [GOV-1 amendment](../../../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#frontcomposer-trusted-publishing-amendment--2026-11-19)
