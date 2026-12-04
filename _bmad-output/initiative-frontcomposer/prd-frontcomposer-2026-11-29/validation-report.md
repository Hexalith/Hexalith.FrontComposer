# Validation Report — Hexalith.FrontComposer

- **PRD** [_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md](../prd-frontcomposer/prd-frontcomposer.md)
- **Rubric** `.agents/skills/bmad-prd/assets/prd-validation-checklist.md`
- **Run at** `2026-11-29T10:31:48Z`
- **Grade** Fair

## Overall verdict

The PRD gives Product and engineering a concrete framework for judging adoption, operator trust and release safety. The November 29 revision needs a clearer command-lifecycle acceptance contract and tighter agreement between its readiness gates, status summaries and canonical UX matrices before it can support G-4 re-approval.

The source review adds two High findings. The PRD and addendum give missing handoff evidence priority over an incident that meets AD-15’s publication-start criteria, and cite superseded approval bytes for the release incident runbook. Together with the command lifecycle finding, these leave the current revision short of the G-4 requirement for a report with zero unresolved Critical or High findings.

## Reviewed snapshot

The reviewers assessed the November 29 working-tree PRD and addendum on base `fc0bdb93e185bc72ba8b19fee5180085966f9c8e`. All nine working-tree Git blob IDs and normalized SHA-256 digests matched the November 29 Story 17.1 source register. Release and runtime status are based on dated repository evidence.

| Reviewed document | Working-tree SHA-256 | Git-normalized SHA-256 |
| --- | --- | --- |
| [prd.md](../prd-frontcomposer/prd-frontcomposer.md) | `266e0e04673baaade40bcad4335095954dc6374f01cd2740fdfcea87d9c7e4db` | `2a013f0c35c331d0b48adc1a0b60c4d9310f1e7bf0203788e6192584787a07a1` |
| [prd-addendum-2026-09-08.md](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md) | `a836f71c865ec070042a18a8b1a3e16c7735d68a3f962cc9e60e7ad906bd722a` | `f03cbb6633bad06b06e7ea791ae3967b03e898faaac0014cb2d077d901b278b0` |

## Dimension verdicts

- Decision-readiness — **thin**. Section 0.1 assigns owners and evidence to each readiness gate. The frontmatter gives document lifecycle, Product approval and readiness separate fields, while §0 dates the last observed release and stop readback. G-5, G-6 and G-7 tie closure to specific evidence and owner decisions. The gate summaries still leave room for conflicting decisions about the extent of release-ledger backfill and whether release re-enable is part of readiness.
- Substance over theater — **strong**. Named journeys explain why relevance, generated scaffolding, failure states and retry budgets matter to adopters and operators. FR-13 uses scoped identity and materiality to make freshness testable. NFR-3 enumerates concrete accessibility outcomes, and NFR-8 gives configuration-dependent reliability bounds. The addendum's rejected alternatives explain why the program retained operator freshness, retired author signing and rejected a runtime rollback.
- Strategic coherence — **adequate**. The thesis has two parts, safer consumption of the generated framework and trustworthy operator behavior. SM-1 tests whether a domain team can adopt the framework, and SM-7, SM-8 and SM-10 test specific operator outcomes. SM-C4 and SM-C5 guard against superficial release evidence. The developer half of the vision could be measured more directly.
- Done-ness clarity — **thin**. Most FRs name observable consequences and the PRD has strong deterministic defaults for generator output, packaging and runtime. The command-lifecycle language leaves two material questions open for a downstream implementer, and the projection state matrix can leave a documented runtime outcome without UX acceptance.
- Scope honesty — **adequate**. The PRD labels the delivered journeys and enumerates explicit non-goals. Server-assigned fresh-row identities, timing-side-channel limits and author signing are addressed where a reader could assume they are included. A3 is indexed with an owner and confirmation condition. Remaining open product work is visible in §12.2, and candidate-bound historical receipts carry their scope limits. The FR-24 and §0.1 wording issues concern gate interpretation and are recorded under Decision-readiness.
- Downstream usability — **thin**. Stable IDs, the status map and the separation of public package inventory from build hosts provide downstream anchors. A definition conflict affects target identity extraction, and the opening migration note uses another authority's gate identifier alongside the PRD's own registry.
- Shape fit — **adequate**. The brownfield, chain-top structure connects operator and adopter journeys to stable requirements and separates past delivery from readiness. The appendices preserve material once useful for narrow incident decisions, with some of that history still competing with active gate language.

## Findings by severity

### Critical (0)

None.

### High (3)

**Command acceptance omits the independent local deadline and overstates retry behavior** (Done-ness clarity, §3 pre-accept/transient retry, FR-14 and FR-15 lines 343–360, NFR-8, SM-10)

FR-15 lists one `Degraded` state and gives `120_000` ms as the polling cap. UX-DR4 and UX-SS-1 distinguish non-terminal Degraded from the terminal local deadline, including when status polling is disabled. AM-24 requires an immediate single terminal notice and SS-26 bars later results from mutating the closed operation. The PRD also says "one transient retry occurs `250` ms after acknowledgement" while canonical UX confines recovery to an unreadable accepted correlation response, permits config to disable it, and keeps the original operation accepted if recovery is skipped or fails. A reviewer following only FR-15 or SM-10 could accept a mounted lifecycle that never settles without polling, or a retry on the wrong accepted path.

**Suggested fix**  
State the acknowledgement-based local deadline independently of request cadence, differentiate Degraded and the exhausted local outcome, link AM-17/AM-24 and SS-24/SS-26, and make each supported polling-disabled setting and the bounded correlation-recovery path explicit acceptance cases under OI-16. [Lifecycle requirement](../prd-frontcomposer/prd-frontcomposer.md#fr-15-surface-command-lifecycle-states) · [Canonical UX](../ux-frontcomposer/ux-frontcomposer.md) · [Success metrics](../prd-frontcomposer/prd-frontcomposer.md#9-success-metrics)

**The PRD gives missing handoff evidence priority over a publication incident** (Source consistency, §5.7 FR-24 line 490, §9 SM-2 line 634, and addendum §1 line 23)

The PRD says a malformed, duplicated, missing, or unauthenticated handoff maps categorically to `missing-artifact`. The November 29 AD-15 rule gives a qualifying `partial-publish-incident` priority first. It specifically covers an authenticated publication-start marker with zero external bytes and a concurrent missing archive, and requires immutable incident preservation. An implementer following FR-24 or the same instruction in Story 17.13 could assign the wrong permanent disposition and omit required recovery evidence.

**Suggested fix**  
Project AD-15’s ordered predicate into FR-24, SM-2, and addendum §1 with an explicit Priority 1 exception. Keep the authenticated deferred-sentinel rules tied to AD-15 and reconcile the matching Story 17.13 criterion. [PRD](../prd-frontcomposer/prd-frontcomposer.md#fr-24-publish-only-evidence-classified-package-artifacts) · [Addendum](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#1-release-evidence-mechanism-moved-from-fr-24--nfr-12--d-6--d-11) · [Architecture projection](../architecture-frontcomposer/architecture-frontcomposer.md#fr-24-release-evidence-architecture) · [Story 17.13](../archive-v6/epics.md#story-1713-a--rel-ledger-1-accept-the-release-ledger-state-model)

**The runbook reference binds GOV-ACCEPT-1 to superseded bytes** (Source consistency, §0.1 G-8 line 39, §12 D-16 line 715, §12.2 OI-15 line 750, and addendum §1 line 27)

D-16, OI-15, and the addendum point to the November 17 approval as their runbook evidence. The Story 17.2 November 29 receipt explicitly supersedes that approval and binds the current runbook to raw SHA-256 `056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340` and Git blob `ef130528d2128e8c3ffc833bf7da3e914f4c867d`. Both reproduced locally. The old receipt is valid history for the tabletop and response targets. Using it as the operative evidence can bind the release posture decision to a different procedure.

**Suggested fix**  
Cite the November 29 replacement for the current runbook and retain the November 17 tabletop separately. Preserve GOV-I review status, Story 17.8’s independent preservation proof obligation, and the open G-8 and re-enable decisions. Reconcile the matching historical projection in the architecture and GOV-1 owner records. [D-16 and OI-15](../prd-frontcomposer/prd-frontcomposer.md#12-decision-and-gate-register) · [Runbook replacement approval](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#revised-runbook-approval-and-verification-confirmation--2026-11-29) · [Story 17.11](../archive-v6/epics.md#story-1711-a--gov-accept-1-accept-the-publication-boundary-and-incident-posture)

### Medium (10)

**Release-ledger closure lists different backfill scopes** (Decision-readiness, §0.1 G-1, FR-24, SM-2, §10, OI-8, Addendum §1)

G-1 requires a ledger for every publication-capable attempt and its State says v4.2.0 through v6.0.0 lack rows. Its Pass condition and the SM-2 state stop their explicit enumeration at v4.5.0, while FR-24 and NC-36 call for evidence-backed rows through v6.0.0 and the addendum's list stops at v4.4.0. The short lists make it difficult to reconcile the milestone's evidence inventory.

**Suggested fix**  
Put the full dated backfill scope and per-attempt dispositions in the G-1 evidence reference, require downloaded-byte evidence for every applicable publication, and use the same inventory from SM-2, FR-24, OI-8, §10 and the addendum. [Gate table](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [Release requirement](../prd-frontcomposer/prd-frontcomposer.md#fr-24-publish-only-evidence-classified-package-artifacts) · [Release mechanism](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#1-release-evidence-mechanism-moved-from-fr-24--nfr-12--d-6--d-11)

**Gate summaries blur approval order** (Decision-readiness, §0 lines 19–20, §0.1 G-8 and G-4, D-16, Addendum §1)

§0 states that per-candidate publication authorization and the readiness milestone are separate decisions. The G-8 State cell includes a "separate re-enable decision" among the remaining obligations, while the addendum says re-enable follows independent verification and Release Owner approval in addition to G-8. Similarly, §0 says Product re-approval follows the "outstanding prerequisites in §0.1," where G-4's own row names the exact prerequisites.

**Suggested fix**  
Keep the production halt in §0 and D-16. In the gate summary, identify which events close G-8, identify the subsequent re-enable decision, and point the Product re-approval sentence directly to the G-4 pass condition. [Document purpose](../prd-frontcomposer/prd-frontcomposer.md#0-document-purpose) · [Gate table](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates)

**The adoption metric leaves the developer productivity claim unmeasured** (Strategic coherence, §1 lines 56–60, UJ-1, SM-1)

The vision promises a single definition and avoiding hand-built admin shells. SM-1 establishes that one adopter rendered one generated projection and command using the three-call path. Its current evidence definition gives no measure for how much bespoke wiring or repeated domain definition can be present before the core benefit is lost.

**Suggested fix**  
Define what "without bespoke framework plumbing" excludes and point to the accepted Tenants proof for those exclusions. If Product wants to claim a broader productivity gain, define a comparative measure separately from the historical G-6 receipt. [Vision](../prd-frontcomposer/prd-frontcomposer.md#1-vision) · [Success metrics](../prd-frontcomposer/prd-frontcomposer.md#9-success-metrics)

**Terminal projection disconnection is outside the enumerated UX state coverage** (Done-ness clarity, FR-11 lines 307–309, FR-12 lines 317–322, SM-8, Addendum §4.3)

FR-12 and SM-8 require `Disconnected` with fallback disabled and distinguish it operationally from reconnecting or polling. FR-11 omits it from the state set that drives the matrix. The addendum calls for a row for each FR-11 state. Canonical UX describes disconnection in SS-11's recovery cell and gives AM-05's spoken state as "Connection lost. Reconnecting." A tester can prove zero polls and zero restarts while leaving the operator-visible action and announcement unspecified.

**Suggested fix**  
Identify the disconnection outcome in FR-11 and the canonical matrix, with its visible meaning, allowed recovery actions, terminal classification and announcement choice under SM-6/OI-16. Preserve the runtime proof recorded by SM-8. [Projection requirements](../prd-frontcomposer/prd-frontcomposer.md#fr-11-render-projection-grids-and-states) · [State matrix obligations](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#43-state-by-surface-and-responsive-evidence) · [Canonical UX](../ux-frontcomposer/ux-frontcomposer.md)

**The Command Target Identity glossary permits a broader reading than FR-13** (Downstream usability, §3 line 115, FR-13 line 330, FR-26 line 513, Addendum §3)

The glossary lists `[CommandTarget]`, a typed provider and `SameAsSource` as alternatives. FR-13/FR-26 and the addendum require the command declaration plus typed provider resolution or `SameAsSource`. An extractor relying on the glossary can derive a fresh-row eligibility test that omits the command declaration.

**Suggested fix**  
Define declaration and resolution as two parts of the same pre-dispatch contract and link the successor contract from the glossary term. [Glossary](../prd-frontcomposer/prd-frontcomposer.md#3-glossary) · [Fresh-row requirement](../prd-frontcomposer/prd-frontcomposer.md#fr-13-mark-fresh-rows-only-through-fc-nip) · [Composition invariants](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#3-fc-nip-composition-invariants-supporting-fr-13--fr-26)

**Historical G-3 dispositions read as current product instructions** (Shape fit, §0.1 lines 48–52 and closing sections lines 766–794)

The main gate, the November 15 review, and the November 16 storage decision restate the timing, lineage and actor rules. Old deadlines and statements such as "16.3 remains in-progress" appear after the Assumptions Index alongside prospective requirements. An extractor must infer which passages govern the next authorized candidate.

**Suggested fix**  
Keep one concise current G-3 disposition with a link to the operative record-ref decision and the approved schedule, capture and receipt conditions. Retain the dated, non-transferable incident and review records in the addendum or linked decision artifacts. [Gate table](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [November 16 record-storage decision](../prd-frontcomposer/prd-frontcomposer.md#approved-g-3-candidate-identity-and-record-storage--2026-11-16)

**The G-2 source handoff points to a prior digest set** (Source consistency, §0.1 G-2 line 35, FR-24 line 495, D-11 line 710, OI-7 line 742, and addendum §2 lines 40–54)

G-2 and OI-7 link to the initial Story 17.1 digest record. Story 17.12 now explicitly requires the November 29 nine-source snapshot to be reproduced from the reviewed commit. The addendum’s latest dated catalog record is also still November 20. The checked-in Builds gitlink at the local base changed to `55d26d55dc7b27a6a274151e88fc5c7c816601a8`; the catalog still selects the 5.1.0 pair and its identity remains separate from EXT-BUILDS-1.

**Suggested fix**  
Link the November 29 digest set as the Story 17.12 review input, identify the reviewed commit prerequisite, and date the updated catalog observation while preserving the previous rows as evidence history. [Current digest set](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-for-the-2026-11-29-course-correction) · [Story 17.12](../archive-v6/epics.md#story-1712-a--gov-accept-2-accept-reconciled-governance-sources) · [Story 16.3 recovery acceptance](../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#hosted-recovery-acceptance-and-policy-retirement--2026-11-29)

**G-3 directs readers to the stopped preflight without the current unblock state** (Source consistency, §0.1 G-3 line 36, §12 D-12 line 711, and November 16 amendment line 794)

Stopping the November 17 slot and routing its CiCd mismatch are valid historical facts. Story 16.3 later records separately authorized hosted recovery and retirement of the consumed policy transition in `2abe157d`. Its current blockers are separate mutation disposition and an authorized preflight, followed by timely exact-candidate Story 16.1 evidence, three migration decisions, and the Release Owner comparison. The canonical gate omits that disposition and the mutation prerequisite.

**Suggested fix**  
Append the dated distinction between completed dependency recovery and the active qualification blockers. Preserve the stopped candidate and evidence limitations and leave G-3 open. [G-3](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [Story 16.3 recovery acceptance](../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#hosted-recovery-acceptance-and-policy-retirement--2026-11-29) · [Approved course correction](../sprint-change-proposal-2026-11-29/sprint-change-proposal-2026-11-29.md)

**The G-4 evidence list hides the focused UX proof and names an earlier revision** (Source consistency, §0.1 G-4 line 45, D-9 line 708, and OI-16 line 751)

The November 29 approved course correction assigns the still-open FL-1, FL-2, and F3 regressions to Story 17.17 and makes its focused results part of Story 17.16’s OI-16 acceptance. The PRD’s current gate and open item cite only the older UX-A through UX-F bundle, and D-9 says re-approval is pending for the November 20 revision while frontmatter says the current revision. Reading the canonical gate alone can miss the focused evidence for narrow navigation, visible status labels, and truthful polling-off command text.

**Suggested fix**  
Link Story 17.17 as a named source of OI-16 evidence, keep UX-A through UX-F and independent Product acceptance, and scope D-9 to the exact current reviewed document pair. [G-4](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [Approved course correction](../sprint-change-proposal-2026-11-29/sprint-change-proposal-2026-11-29.md#planning-approval-receipt--2026-11-29) · [Story 17.16](../archive-v6/epics.md#story-1716-a--prd-app-1-record-final-product-readiness) · [Story 17.17](../archive-v6/epics.md#story-1717-i-fix-navigation-status-labels-and-pending-command-text)

**The enabled fallback lane limit and storage cap are described as fixed** (Source consistency, §5.2 FR-9 line 278, §5.3 FR-12 line 321, and §6 NFR-8/9 lines 572–573)

The PRD specifies “at most `8` lanes” when fallback polling is enabled and “at most `LocalStorageMaxEntries=500`”. The options define defaults of 8 and 500 with supported ranges of 1–100 and 50–10,000, respectively. The fallback scheduler and storage service enforce the configured values. NFR-9 similarly presents the configurable pending-command and unfiltered-item defaults as caps. A valid configured cap could fail a literal reading of the FR.

**Suggested fix**  
Call each value a default and bind acceptance to the configured cap within its validated range. Keep the new zero-interval terminal-disconnect case in FR-12/SM-8. [PRD runtime requirements](../prd-frontcomposer/prd-frontcomposer.md#5-features-and-functional-requirements) · [FcShellOptions](../../../src/Hexalith.FrontComposer.Shell/Options/FcShellOptions.cs) · [Fallback scheduler](../../../src/Hexalith.FrontComposer.Shell/Infrastructure/ProjectionConnection/ProjectionFallbackRefreshScheduler.cs) · [Storage service](../../../src/Hexalith.FrontComposer.Shell/Infrastructure/Storage/LocalStorageService.cs)

### Low (2)

**The MCP migration gate has an unqualified external identifier** (Downstream usability, opening callout line 12, §3 line 138, §0.1 G-4, §5.5)

The callout says "FK01–FK04 and G4" without naming the source authority or explaining `G4`. In the same document, `G-4` denotes Product re-approval. The distinction becomes especially easy to miss when a story consumes the opening paragraph by itself.

**Suggested fix**  
Qualify the external migration gate and name its canonical record next to the ID. [Opening disposition](../prd-frontcomposer/prd-frontcomposer.md) · [MCP retirement](../prd-frontcomposer/prd-frontcomposer.md#55-mcp-agent-surface)

**The projection role examples omit the actual attribute values** (Source consistency, §3 Glossary line 108)

The glossary gives “list, timeline, card” as examples of the attribute value. The declared enum includes `ActionQueue`, `StatusOverview`, `DetailRecord`, `Timeline`, and `Dashboard`. An adopter copying List or Card would produce an invalid reference.

**Suggested fix**  
Use exact enum members as examples and describe view shapes in prose. [PRD glossary](../prd-frontcomposer/prd-frontcomposer.md#3-glossary) · [ProjectionRole enum](../../../src/Hexalith.FrontComposer.Contracts/Attributes/ProjectionRole.cs)

## Mechanical notes

- FR-1 through FR-30 are present, with FR-19a and FR-29.1–FR-29.7 retained. SM-2a and retired SM-C1/SM-C3 are documented, and UJ-1 through UJ-6 all have named protagonists.
- Active assumption A3 appears inline in §4 and in §13. Retired A1/A2 include dispositions, and §11 points to A3.
- D-9 names the "November 20 revision" while frontmatter says `updated: 2026-11-29`. Use current-revision wording in D-9 and keep November 20 as dated history in §0.
- The assessed SHA-256 pair is `266e0e04673baaade40bcad4335095954dc6374f01cd2740fdfcea87d9c7e4db` for `prd.md` and `a836f71c865ec070042a18a8b1a3e16c7735d68a3f962cc9e60e7ad906bd722a` for `prd-addendum-2026-09-08.md`.

## Reviewer files

- [review-rubric.md](review-rubric.md)
- [review-source-consistency.md](review-source-consistency.md)

### Source consistency

The November 29 working-tree PRD and addendum preserve the halted publication posture, pending Product re-approval, and separate exact-candidate qualification obligations. Two high findings remain. The release ledger requirements contradict AD-15’s incident precedence, and the current runbook evidence points to a superseded approval. Four medium and one low finding affect gate handoff or the supported operator configuration.

### Corroborated changes and review boundary

The September-run memlog’s four November 29 changes appear in the current pair. FR-12, FR-29.2, NFR-8, and SM-8 now cover terminal disconnection with polling disabled. FR-23 and OI-19 distinguish previously delivered DOC-A/B coverage from G-4 candidate evidence. §8.2 treats PLAN-INT-2 as completed and routes later defects separately. Addendum §2 separates currently supported policy keys from the two planned G-8 controls. The November 20 carry-forward record preserves the dated release-stop observations, distinct publication topology and credential scope, local CLI and coupled MCP migration boundaries, exact candidate and approval separation, and pending Fluent acceptance. F11 and F12 require newer source projections as identified above. [September-run memlog](../prd-frontcomposer-2026-09-08/.memlog.md) · [November 20 update reconciliation](../prd-frontcomposer-2026-11-20/update/reconcile-validation.md)

I reproduced all nine SHA-256 and Git blob pairs from the November 29 Story 17.1 register. The PRD, addendum, architecture, and spine differ from local base `fc0bdb93e185bc72ba8b19fee5180085966f9c8e`; the five other registered source blobs match that base. Raw UTF-8/CRLF SHA-256 of the reviewed PRD is `266e0e04673baaade40bcad4335095954dc6374f01cd2740fdfcea87d9c7e4db` and of the reviewed addendum is `a836f71c865ec070042a18a8b1a3e16c7735d68a3f962cc9e60e7ad906bd722a`. This comparison covers repository records and current local files. Live repository settings, hosted jobs, and production publication status are outside this review. [November 29 source identities](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-for-the-2026-11-29-course-correction)
