# Validation Report — Hexalith.FrontComposer

- **PRD** [_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md](../../prd-frontcomposer/prd-frontcomposer.md)
- **Rubric** `.agents/skills/bmad-prd/assets/prd-validation-checklist.md`
- **Run at** `2026-11-29T10:45:22Z`
- **Grade** Excellent

## Overall verdict

The November 29 update resolves the rubric findings about command lifecycle, projection disconnection, readiness decisions, adoption evidence, target identity, and historical G-3 instructions. The PRD and addendum define the evidence and decisions that remain due with no unresolved rubric findings. Product re-approval and the v1.0 milestone remain open under the gate register.

The source-consistency review also reports zero findings. The reconciliation maps all fifteen original findings to the revised documentation and the remaining evidence obligations. OI-4, OI-16 and OI-19 still require their candidate evidence or owner decisions before the Product Owner records D-9 re-approval. [Finding-by-finding reconciliation](reconcile-validation.md) · [Readiness gates](../../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates)

## Reviewed snapshot

The reviewers assessed the revised November 29 working-tree PRD and addendum against the current repository records on base `539adef990b1f1a540f1ee7b0ab09c25f074231d`. All nine working-tree Git blob IDs and normalized SHA-256 digests matched the Story 17.1 post-update source register. Release and runtime status are based on dated repository evidence.

| Reviewed document | Working-tree SHA-256 | Git-normalized SHA-256 |
| --- | --- | --- |
| [prd.md](../../prd-frontcomposer/prd-frontcomposer.md) | `203b5abe19a9726d1b84970408151d683fc5dd4f9fcb199b1f2ea549f52a8fda` | `9ea8d31104295579c6e892909ed01ad1277fa5829b48997078f13113750c0382` |
| [prd-addendum-2026-09-08.md](../../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md) | `7f6bdb8254d76ca3b1a2e3e75ddc25986282bb114ced4921b89fb06decbd4a4f` | `4c6cae0c33706a40842fbcc3836c297e3e1076098afffd841ce0db6164e5dcbc` |

## Dimension verdicts

- Decision-readiness — **strong**. G-1, FR-24, SM-2, OI-8 and Addendum §1 agree that fourteen known tags from v4.2.0 through v6.0.0 require evidence-backed attempt records. The v4.1.1 hash and approval residual is separate, and every applicable publication requires verified downloaded bytes. FR-24 invokes AD-15's precedence and explicitly preserves qualifying incidents when external inspection finds zero bytes and required evidence is missing.

G-2 and OI-13 both require exact source-digest acceptance from Product and the Release Owner. G-4 and D-9 bind the approval to the current PRD and addendum and list OI-4, OI-16 and OI-19 as prerequisites. G-8 requires conformance closure first. The Release Owner makes a separate re-enable decision after the incident runbook prerequisites are satisfied. The November 29 runbook receipt matches the local document digest and Git blob. [Readiness gate table](../../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [Open items](../../prd-frontcomposer/prd-frontcomposer.md#122-open-items-and-approved-work-mapping)
- Substance over theater — **strong**. The named baseline journeys connect concrete adopter and operator jobs to observable decisions. FR-13 retains scoped, pre-dispatch identity and independent materiality for operator freshness. NFR-3 names exact accessibility conditions, and NFR-8/NFR-9 distinguish configured limits from defaults. The addendum now carries the visible status-label decision from UX-DR2, including a persistent accessible name and supporting tooltip. [User journeys](../../prd-frontcomposer/prd-frontcomposer.md#24-key-user-journeys) · [Non-functional requirements](../../prd-frontcomposer/prd-frontcomposer.md#6-cross-cutting-non-functional-requirements) · [Status-label authority](../../ux-frontcomposer/ux-frontcomposer.md#ux-dr2---semantic-status-slots)
- Strategic coherence — **strong**. The vision continues to connect safe framework consumption and trustworthy operator outcomes. SM-1 defines the demonstrated adopter value as generated registration, projection and form with zero handwritten equivalents or replacement domain registrations for the demonstrated surfaces. It permits the normal bootstrap and EventStore registrations. The historical Tenants receipt covers render and registration for its exact candidate. SM-7, SM-8 and SM-10 measure operator outcomes. SM-C4 and SM-C5 protect release safety and evidence integrity. [Vision](../../prd-frontcomposer/prd-frontcomposer.md#1-vision) · [Success metrics](../../prd-frontcomposer/prd-frontcomposer.md#9-success-metrics)
- Done-ness clarity — **strong**. FR-14, FR-15, NFR-8 and SM-10 now distinguish zero pre-acceptance retries, non-terminal Degraded and the acknowledgement-based local terminal deadline. Each polling-off setting independently disables requests while preserving the deadline. Accepted-correlation recovery uses one bounded request with the original identity and payload only when enabled and applicable. Canonical UX ties the intermediate and terminal outcomes to AM-17 and AM-24, with focused current-candidate verification under OI-16.

FR-11 and FR-12 now cover terminal projection disconnection when fallback is off. SS-50 and AM-32 specify the visible meaning, reading and manual-refresh options, terminal automatic recovery and deduplicated polite announcement. OI-16 assigns Framework implementation and UX/QA verification. Story 11.2 remains evidence for the runtime disconnection. The focused operator-visible transition and Story 17.17 evidence remain due under OI-16. [Command lifecycle requirement](../../prd-frontcomposer/prd-frontcomposer.md#fr-15-surface-command-lifecycle-states) · [Projection recovery](../../prd-frontcomposer/prd-frontcomposer.md#fr-12-maintain-projection-freshness-and-realtime-behavior) · [UX state matrix](../../ux-frontcomposer/ux-frontcomposer.md#ux-ss-1---state-by-surface-acceptance-matrix)
- Scope honesty — **adequate**. The requirements distinguish delivered runtime behavior, exact-candidate historical evidence, outstanding work and decisions. Section 8.3 explicitly names excluded MVP capabilities. A3 remains recorded with its owner and confirmation condition, and the server-allocated identity exclusion remains attached to the fresh-row requirement. Open source acceptance, implementation, UX evidence and external action prerequisites remain visible in §12.2. [Milestone scope](../../prd-frontcomposer/prd-frontcomposer.md#8-mvp-and-milestone-scope) · [Assumptions](../../prd-frontcomposer/prd-frontcomposer.md#13-assumptions-index)
- Downstream usability — **strong**. The glossary uses the exact five ProjectionRole values and separates a command's `[CommandTarget]` declaration from the provider or `SameAsSource` resolution. The opening migration disposition now qualifies the external McpCli G4 gate separately from PRD G-4. Stable requirement, journey, metric and gate IDs support selective extraction. Exact delivery and evidence paths link the remaining UX and release work to their owning project records. [Glossary](../../prd-frontcomposer/prd-frontcomposer.md#3-glossary) · [MCP retirement](../../prd-frontcomposer/prd-frontcomposer.md#55-mcp-agent-surface) · [Composition invariants](../../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#3-fc-nip-composition-invariants-supporting-fr-13--fr-26)
- Shape fit — **strong**. The technically detailed brownfield structure still serves an adopter framework and operator shell. The current §0.1 G-3 rule presents the bounded authority, capture and receipt obligations in one place. The shortened November 15 and 16 sections link dated owner decisions and keep their observations scoped to their historical candidates. The separate runtime, UX, release and approval evidence chains remain traceable. [Readiness gate table](../../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [Record-storage decision](../../prd-frontcomposer/prd-frontcomposer.md#approved-g-3-candidate-identity-and-record-storage--2026-11-16)

## Findings by severity

### Critical (0)

None.

### High (0)

None.

### Medium (0)

None.

### Low (0)

None.

## Mechanical notes

- Stable FR, UJ and SM IDs remain present, including FR-19a, FR-29.1–FR-29.7, and SM-2a. All six journeys have named protagonists. A3 round-trips through the Assumptions Index and A1/A2 retain their retirement dispositions.
- G-1, G-2, G-3, G-4 and G-8 remain open. G-5, G-6 and G-7 retain their candidate-scoped closures. Product re-approval remains pending and the readiness milestone remains false.
- All nine Git-clean source digests and blob IDs in the refreshed Story 17.1 register reproduced. The catalog snapshot at `54ebcdf3` selects Fluent Components and Icons 5.1.0 from Builds `e66d782a`. The later runtime-installer commit `539adef9` retained that gitlink and the EventStore gitlink.
- The assessed raw SHA-256 pair is `203b5abe19a9726d1b84970408151d683fc5dd4f9fcb199b1f2ea549f52a8fda` for `prd.md` and `7f6bdb8254d76ca3b1a2e3e75ddc25986282bb114ced4921b89fb06decbd4a4f` for `prd-addendum-2026-09-08.md`.

## Reviewer files

- [Finding-by-finding reconciliation](reconcile-validation.md)
- [review-rubric.md](review-rubric.md)
- [review-source-consistency.md](review-source-consistency.md)

### Source consistency

The revised PRD and addendum now project the current governed-release and operator-acceptance sources consistently. All 15 findings in the original validation report are accounted for in the update reconciliation. I found zero unresolved Critical, High, Medium or Low source-consistency findings in the updated document pair. The related implementation and owner gates remain open on the evidence specified in the PRD. [Original validation](../validation-report.md) · [Update reconciliation](reconcile-validation.md)

### Publication governance and evidence

FR-24, SM-2, addendum §1, the architecture projection and Stories 17.6 and 17.13 apply the ordered AD-15 predicates. A qualifying publication-start or external-effect case that fails the compliant-candidate conditions takes Priority 1, including the explicit case of no external bytes and a required archive missing after publication started. The remaining dispositions follow only when no higher-priority rule decides the attempt. Authenticated deferral precedes the phase-required-artifact check. G-1 and the supporting passages consistently cover the fourteen known missing tags from v4.2.0 to v6.0.0, the v4.1.1 approval residual and later applicable observations. The release classifier, evidence-backed per-attempt records and incident preservation remain open. [FR-24](../../prd-frontcomposer/prd-frontcomposer.md#fr-24-publish-only-evidence-classified-package-artifacts) · [Architecture projection](../../architecture-frontcomposer/architecture-frontcomposer.md#fr-24-release-evidence-architecture) · [Story 17.13](../../archive-v6/epics.md#story-1713-a--rel-ledger-1-accept-the-release-ledger-state-model)

The current runbook bytes reproduce the November 29 approval’s raw SHA-256 `056c0b80757813198b92842ae38207a1ff3ee3a2368526b10062408a4afdc340` and Git blob `ef130528d2128e8c3ffc833bf7da3e914f4c867d`. D-16, OI-15, the addendum, the architecture projection, Story 17.11 and the current GOV-1 decision records cite the replacement receipt. The ratified spine and the earlier tabletop retain their dated scope. GOV-I remains in review, Story 17.8 still requires independent preservation proof, and re-enable remains a separate Release Owner decision after G-8 conformance and runbook prerequisites. [November 29 runbook approval](../../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#revised-runbook-approval-and-verification-confirmation--2026-11-29) · [Owner decisions](../../spec-gov-1/owner-decisions.md)

### Runtime, UX and readiness

G-3 and D-12 distinguish the stopped November 17 slot from the completed hosted recovery and consumed policy-transition retirement. The November 15 and 16 authorities supply the operative qualification window and durable record-ref rules. The mutation disposition, separately authorized preflight, exact-candidate Story 16.1 evidence, three decisions and final Release Owner comparison remain required. [G-3 and timing](../../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates) · [Hosted recovery](../../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#hosted-recovery-acceptance-and-policy-retirement--2026-11-29)

FR-15 and SM-10 match UX-DR4 and the state/announcement matrices on elapsed time measured from acknowledgement for the independent local deadline, each polling-off setting, the interim and terminal outcomes, and optional accepted correlation recovery. FR-12 and SM-8 preserve Story 11.2’s disabled-fallback runtime behavior. Canonical UX SS-50/AM-32 and OI-16 now explicitly assign the outstanding truthful terminal-disconnection text and announcement to Framework, with UX and QA candidate verification. The current component still uses the fallback polling copy on disconnection, so that delta stays open. Story 17.17 owns its three approved regressions and supplies their focused evidence before Story 17.16. D-9 requires approval of the current exact pair after the named G-4 prerequisites. [UX matrix](../../ux-frontcomposer/ux-frontcomposer.md#ux-ss-1---state-by-surface-acceptance-matrix) · [Current disconnected rendering](../../../../src/Hexalith.FrontComposer.Shell/Components/EventStore/FcProjectionConnectionStatus.razor) · [Current announcement selection](../../../../src/Hexalith.FrontComposer.Shell/Components/EventStore/FcProjectionConnectionStatus.razor.cs) · [OI-16](../../prd-frontcomposer/prd-frontcomposer.md#122-open-items-and-approved-work-mapping)

The configured Shell limits, exact target identity declaration and resolution, ProjectionRole values and qualified McpCli retirement gate now match their owning sources. SM-1 defines the absence of handwritten substitutes for the adjudicated Tenants render and registrations. The historical Tenants receipt still establishes render and registration for its exact candidate. [Shell options](../../../../src/Hexalith.FrontComposer.Shell/Options/FcShellOptions.cs) · [ProjectionRole](../../../../src/Hexalith.FrontComposer.Contracts/Attributes/ProjectionRole.cs) · [McpCli inventory](../../../../README.md#legacy-compatibility-surfaces) · [Tenants acceptance](../../legacy-evidence/tests/tenants-g6-product-decision-2026-09-26.md)

### Reviewed identities and limits

The post-update Story 17.1 register’s nine Git blob IDs and normalized SHA-256 digests all reproduced from the working tree. Four registered files differ from the checked-in content at the final register base and checked local HEAD `539adef990b1f1a540f1ee7b0ab09c25f074231d`: the PRD, addendum, architecture projection and GOV-1 implementation story. The other five registered files match that base. The register supplies the working-tree review identities. Story 17.12 still requires reproduction from the eventual reviewed commit and independent Product and Release Owner acceptance. [Post-update source identities](../../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-after-the-2026-11-29-prd-update)

The validation base `fc0bdb93` recorded Builds `55d26d55`. The catalog snapshot at `54ebcdf3` and the final register base both recorded Builds `e66d782a`. The addendum identity register holds the dated pin details referenced by FR-24 and D-11. Both committed catalogs pin Fluent Components and Icons 5.1.0, with the current exact-candidate Quality and OI-4 approval separately required. The review used repository snapshots and dated evidence and performed no hosted qualification, production-setting read or publication operation.

The raw UTF-8/CRLF SHA-256 pair assessed in this pass was `203b5abe19a9726d1b84970408151d683fc5dd4f9fcb199b1f2ea549f52a8fda` for the PRD and `7f6bdb8254d76ca3b1a2e3e75ddc25986282bb114ced4921b89fb06decbd4a4f` for the addendum. G-1, G-2, G-3, G-4, and G-8 remain open, and Product re-approval and the v1.0 milestone retain their pending and false states.
