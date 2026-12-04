# PRD Quality Review — Hexalith.FrontComposer

## Overall verdict

The PRD gives Product and engineering a concrete framework for judging adoption, operator trust and release safety. The November 29 revision needs a clearer command-lifecycle acceptance contract and tighter agreement between its readiness gates, status summaries and canonical UX matrices before it can support G-4 re-approval.

## Decision-readiness — thin

Section 0.1 assigns owners and evidence to each readiness gate. The frontmatter gives document lifecycle, Product approval and readiness separate fields, while §0 dates the last observed release and stop readback. G-5, G-6 and G-7 tie closure to specific evidence and owner decisions. The gate summaries still leave room for conflicting decisions about the extent of release-ledger backfill and whether release re-enable is part of readiness.

### Findings

- **medium** Release-ledger closure lists different backfill scopes (§0.1 G-1, FR-24, SM-2, §10, OI-8, Addendum §1) — G-1 requires a ledger for every publication-capable attempt and its State says v4.2.0 through v6.0.0 lack rows. Its Pass condition and the SM-2 state stop their explicit enumeration at v4.5.0, while FR-24 and NC-36 call for evidence-backed rows through v6.0.0 and the addendum's list stops at v4.4.0. The short lists make it difficult to reconcile the milestone's evidence inventory. *Fix:* Put the full dated backfill scope and per-attempt dispositions in the G-1 evidence reference, require downloaded-byte evidence for every applicable publication, and use the same inventory from SM-2, FR-24, OI-8, §10 and the addendum. [Gate table](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [Release requirement](../prd-frontcomposer/prd-frontcomposer.md#fr-24-publish-only-evidence-classified-package-artifacts) · [Release mechanism](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#1-release-evidence-mechanism-moved-from-fr-24--nfr-12--d-6--d-11)
- **medium** Gate summaries blur approval order (§0 lines 19–20, §0.1 G-8 and G-4, D-16, Addendum §1) — §0 states that per-candidate publication authorization and the readiness milestone are separate decisions. The G-8 State cell includes a "separate re-enable decision" among the remaining obligations, while the addendum says re-enable follows independent verification and Release Owner approval in addition to G-8. Similarly, §0 says Product re-approval follows the "outstanding prerequisites in §0.1," where G-4's own row names the exact prerequisites. *Fix:* Keep the production halt in §0 and D-16. In the gate summary, identify which events close G-8, identify the subsequent re-enable decision, and point the Product re-approval sentence directly to the G-4 pass condition. [Document purpose](../prd-frontcomposer/prd-frontcomposer.md#0-document-purpose) · [Gate table](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates)

## Substance over theater — strong

Named journeys explain why relevance, generated scaffolding, failure states and retry budgets matter to adopters and operators. FR-13 uses scoped identity and materiality to make freshness testable. NFR-3 enumerates concrete accessibility outcomes, and NFR-8 gives configuration-dependent reliability bounds. The addendum's rejected alternatives explain why the program retained operator freshness, retired author signing and rejected a runtime rollback.

## Strategic coherence — adequate

The thesis has two parts, safer consumption of the generated framework and trustworthy operator behavior. SM-1 tests whether a domain team can adopt the framework, and SM-7, SM-8 and SM-10 test specific operator outcomes. SM-C4 and SM-C5 guard against superficial release evidence. The developer half of the vision could be measured more directly.

### Findings

- **medium** The adoption metric leaves the developer productivity claim unmeasured (§1 lines 56–60, UJ-1, SM-1) — The vision promises a single definition and avoiding hand-built admin shells. SM-1 establishes that one adopter rendered one generated projection and command using the three-call path. Its current evidence definition gives no measure for how much bespoke wiring or repeated domain definition can be present before the core benefit is lost. *Fix:* Define what "without bespoke framework plumbing" excludes and point to the accepted Tenants proof for those exclusions. If Product wants to claim a broader productivity gain, define a comparative measure separately from the historical G-6 receipt. [Vision](../prd-frontcomposer/prd-frontcomposer.md#1-vision) · [Success metrics](../prd-frontcomposer/prd-frontcomposer.md#9-success-metrics)

## Done-ness clarity — thin

Most FRs name observable consequences and the PRD has strong deterministic defaults for generator output, packaging and runtime. The command-lifecycle language leaves two material questions open for a downstream implementer, and the projection state matrix can leave a documented runtime outcome without UX acceptance.

### Findings

- **high** Command acceptance omits the independent local deadline and overstates retry behavior (§3 pre-accept/transient retry, FR-14 and FR-15 lines 343–360, NFR-8, SM-10) — FR-15 lists one `Degraded` state and gives `120_000` ms as the polling cap. UX-DR4 and UX-SS-1 distinguish non-terminal Degraded from the terminal local deadline, including when status polling is disabled. AM-24 requires an immediate single terminal notice and SS-26 bars later results from mutating the closed operation. The PRD also says "one transient retry occurs `250` ms after acknowledgement" while canonical UX confines recovery to an unreadable accepted correlation response, permits config to disable it, and keeps the original operation accepted if recovery is skipped or fails. A reviewer following only FR-15 or SM-10 could accept a mounted lifecycle that never settles without polling, or a retry on the wrong accepted path. *Fix:* State the acknowledgement-based local deadline independently of request cadence, differentiate Degraded and the exhausted local outcome, link AM-17/AM-24 and SS-24/SS-26, and make each supported polling-disabled setting and the bounded correlation-recovery path explicit acceptance cases under OI-16. [Lifecycle requirement](../prd-frontcomposer/prd-frontcomposer.md#fr-15-surface-command-lifecycle-states) · [Canonical UX](../ux-frontcomposer/ux-frontcomposer.md) · [Success metrics](../prd-frontcomposer/prd-frontcomposer.md#9-success-metrics)
- **medium** Terminal projection disconnection is outside the enumerated UX state coverage (FR-11 lines 307–309, FR-12 lines 317–322, SM-8, Addendum §4.3) — FR-12 and SM-8 require `Disconnected` with fallback disabled and distinguish it operationally from reconnecting or polling. FR-11 omits it from the state set that drives the matrix. The addendum calls for a row for each FR-11 state. Canonical UX describes disconnection in SS-11's recovery cell and gives AM-05's spoken state as "Connection lost. Reconnecting." A tester can prove zero polls and zero restarts while leaving the operator-visible action and announcement unspecified. *Fix:* Identify the disconnection outcome in FR-11 and the canonical matrix, with its visible meaning, allowed recovery actions, terminal classification and announcement choice under SM-6/OI-16. Preserve the runtime proof recorded by SM-8. [Projection requirements](../prd-frontcomposer/prd-frontcomposer.md#fr-11-render-projection-grids-and-states) · [State matrix obligations](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#43-state-by-surface-and-responsive-evidence) · [Canonical UX](../ux-frontcomposer/ux-frontcomposer.md)

## Scope honesty — adequate

The PRD labels the delivered journeys and enumerates explicit non-goals. Server-assigned fresh-row identities, timing-side-channel limits and author signing are addressed where a reader could assume they are included. A3 is indexed with an owner and confirmation condition. Remaining open product work is visible in §12.2, and candidate-bound historical receipts carry their scope limits. The FR-24 and §0.1 wording issues concern gate interpretation and are recorded under Decision-readiness.

## Downstream usability — thin

Stable IDs, the status map and the separation of public package inventory from build hosts provide downstream anchors. A definition conflict affects target identity extraction, and the opening migration note uses another authority's gate identifier alongside the PRD's own registry.

### Findings

- **medium** The Command Target Identity glossary permits a broader reading than FR-13 (§3 line 115, FR-13 line 330, FR-26 line 513, Addendum §3) — The glossary lists `[CommandTarget]`, a typed provider and `SameAsSource` as alternatives. FR-13/FR-26 and the addendum require the command declaration plus typed provider resolution or `SameAsSource`. An extractor relying on the glossary can derive a fresh-row eligibility test that omits the command declaration. *Fix:* Define declaration and resolution as two parts of the same pre-dispatch contract and link the successor contract from the glossary term. [Glossary](../prd-frontcomposer/prd-frontcomposer.md#3-glossary) · [Fresh-row requirement](../prd-frontcomposer/prd-frontcomposer.md#fr-13-mark-fresh-rows-only-through-fc-nip) · [Composition invariants](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#3-fc-nip-composition-invariants-supporting-fr-13--fr-26)
- **low** The MCP migration gate has an unqualified external identifier (opening callout line 12, §3 line 138, §0.1 G-4, §5.5) — The callout says "FK01–FK04 and G4" without naming the source authority or explaining `G4`. In the same document, `G-4` denotes Product re-approval. The distinction becomes especially easy to miss when a story consumes the opening paragraph by itself. *Fix:* Qualify the external migration gate and name its canonical record next to the ID. [Opening disposition](../prd-frontcomposer/prd-frontcomposer.md) · [MCP retirement](../prd-frontcomposer/prd-frontcomposer.md#55-mcp-agent-surface)

## Shape fit — adequate

The brownfield, chain-top structure connects operator and adopter journeys to stable requirements and separates past delivery from readiness. The appendices preserve material once useful for narrow incident decisions, with some of that history still competing with active gate language.

### Findings

- **medium** Historical G-3 dispositions read as current product instructions (§0.1 lines 48–52 and closing sections lines 766–794) — The main gate, the November 15 review, and the November 16 storage decision restate the timing, lineage and actor rules. Old deadlines and statements such as "16.3 remains in-progress" appear after the Assumptions Index alongside prospective requirements. An extractor must infer which passages govern the next authorized candidate. *Fix:* Keep one concise current G-3 disposition with a link to the operative record-ref decision and the approved schedule, capture and receipt conditions. Retain the dated, non-transferable incident and review records in the addendum or linked decision artifacts. [Gate table](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [November 16 record-storage decision](../prd-frontcomposer/prd-frontcomposer.md#approved-g-3-candidate-identity-and-record-storage--2026-11-16)

## Mechanical notes

- FR-1 through FR-30 are present, with FR-19a and FR-29.1–FR-29.7 retained. SM-2a and retired SM-C1/SM-C3 are documented, and UJ-1 through UJ-6 all have named protagonists.
- Active assumption A3 appears inline in §4 and in §13. Retired A1/A2 include dispositions, and §11 points to A3.
- D-9 names the "November 20 revision" while frontmatter says `updated: 2026-11-29`. Use current-revision wording in D-9 and keep November 20 as dated history in §0.
- The assessed SHA-256 pair is `266e0e04673baaade40bcad4335095954dc6374f01cd2740fdfcea87d9c7e4db` for `prd.md` and `a836f71c865ec070042a18a8b1a3e16c7735d68a3f962cc9e60e7ad906bd722a` for `prd-addendum-2026-09-08.md`.
