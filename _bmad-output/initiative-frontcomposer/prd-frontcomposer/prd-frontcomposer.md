---
title: "Hexalith.FrontComposer Product Requirements Document"
status: "final"
product_approval: "pending-reapproval (D-9 amendment required for the current revision)"
v1_readiness_milestone_reached: false
created: "2026-07-05"
updated: "2026-11-29"
type: "prd"
---

# PRD: Hexalith.FrontComposer

> **Current McpCli disposition (Story 5.11 candidate):** Generated command tools, projection/skill resources and lifecycle subscriptions below are historical migration sources. Eligible business data requires an owner-decorated Gateway Query; K07 documentation and K08 synthetic lifecycle are withdrawn. The K13 inspect/migrate compiler is retained local tooling under merged AI.Tools plan 1.2.0, never retired or migrated to generic diagnostics. The McpCli technical-tools inventory gate G4 couples retirement of the host and Projects plug-in after FK01–FK04 and the remaining consumer and evidence conditions close. [McpCli retirement inventory](../../../README.md#legacy-compatibility-surfaces)


## 0. Document Purpose

This PRD is for Product, Architecture, UX, developer agents, and downstream BMAD story workflows preparing Hexalith.FrontComposer for the v1.0 readiness milestone. It consolidates the delivered product baseline, the completed post-MVP remediation program, and the remaining milestone gates into one product requirements source of record.

- **Release status.** The v1.0 readiness milestone and per-candidate publication authorization are separate decisions. The latest tag observed on November 16 was v6.0.0; four additional legacy release tags (`v6.0.1`, `v6.1.0`, `v6.2.0`, `v6.3.0`; `PUBLISHED_BASELINE_VERSION = "6.2.0"`) were subsequently published after the November 19 09:36/09:40 UTC literal-`false` readbacks without a recorded exception or re-enable decision. Production must stay halted under D-16. The checked-in FrontComposer publisher runs candidate code in its protected job and remains nonconformant (NC-34). The November 16 read returned `HEXALITH_RELEASE_PUBLISH_ENABLED=true`. On November 19 the administrator set it to literal `false`, and authenticated reads confirmed the stop at 09:36 and 09:40 UTC (NC-35 at those times). Because four legacy releases (`v6.0.1`–`v6.3.0`) followed without a recorded exception or re-enable decision, a fresh authenticated NC-35 literal-`false` readback is required before G-8 qualification while keeping the latest `Hexalith.Builds` revision. A green run, protected-environment approval or a future `true` value cannot authorize release. No bounded exception has been approved. All post-halt legacy publications (`v4.5.0` through `v6.3.0`; 18 missing tags total from `v4.2.0` through `v6.3.0`) retain their incident and ledger obligations (NC-36). The Release Owner retains responsibility for incident disposition and any future re-enable decision. [NC-35 readback](../architecture-gov-1-2026-07-19/nonconformance-register-2026-09-08.md#nc-35-stop-observation-on-2026-11-19)
- **Product re-approval is pending (G-4/D-9).** The Product Owner must approve the exact PRD and addendum after the prerequisites in the G-4 row close. The readiness milestone requires closure of every gate in §0.1.
- **Tool ownership.** FrontComposer retains the local compiler CLI. Its MCP host and the Projects plug-in share the retirement conditions in §§5.5–5.6. [Ownership and inventory](../../../README.md#legacy-compatibility-surfaces)
- **Single canonical copy.** `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md` is the only source of record. The 2026-07-05 BMad run copy is archived and immutable under `_bmad-output/planning-artifacts/archive/prds/prd-frontcomposer-2026-07-05/`. The 2026-09-08 run folder `_bmad-output/planning-artifacts/prds/prd-frontcomposer-2026-09-08/` holds the validation reviews and the decision memlog (`../.memlog.md`). The [November 20 validation](../prd-frontcomposer-2026-11-20/validation-report.md) assessed the previous text. The [update review](../prd-frontcomposer-2026-11-20/update/review-update.md) identifies the revised files and checks each finding. The [November 29 validation](../prd-frontcomposer-2026-11-29/validation-report.md) assessed the pre-update pair. The [update reconciliation](../prd-frontcomposer-2026-11-29/update/reconcile-validation.md) records the disposition of each finding.
- **Addendum.** Mechanism, rejected alternatives, qualitative UX rules, and the source inventory live in `_bmad-output/initiative-frontcomposer/prd-addendum-2026-09-08/prd-addendum-2026-09-08.md`. `../architecture-frontcomposer/architecture-frontcomposer.md` and `../ux-frontcomposer/ux-frontcomposer.md` remain the canonical technical and UX planning sources (D-2).
- Requirements were source-derived from `_bmad-output/initiative-frontcomposer/*.md`, `_bmad-output/contracts/*.md`, `_bmad-output/implementation-artifacts/*`, and `_bmad-output/project-docs/*.md`; the latter is provenance only and is superseded by `_bmad-output/contracts/` and `../architecture-frontcomposer/architecture-frontcomposer.md` where they disagree (§11). Inline `[ASSUMPTION]` callouts are indexed in §13; open items are listed in §12.2. Identifier families used in this document (H/M, AD-n, DW-n, E9-AI-n, OI-n, G-n) are defined in §3.

### 0.1 V1.0 Readiness Milestone Gates

This table is the only authority on what still separates the product from the readiness milestone. States without a newer dated update retain the 2026-09-22 inspection point. D-9 may not read "Blocks: None" while any row is open. Evidence gates are closed by an artifact; approval gates are closed by a named approver citing the artifact they read. Anything not listed here is one of the following: a regression baseline or closed record (§5.0), an explicitly non-gating residual (§12.2), or an assumption (§13). These non-gating items cannot change milestone truth; each retains its owner and closure condition.

**Evidence gates**

| Gate | Pass condition | Owner | Evidence artifact | State |
| --- | --- | --- | --- | --- |
| G-1 Release ledger closure | The Release Owner maintains an append-only, attempt-keyed ledger for every publication-capable attempt, including failed, cancelled, deferred, no-releasable, and partial-publication paths. v4.1.1 retains its published-byte verification and pending owner hash/sign-off; each of the eighteen known missing tags from v4.2.0 through v6.3.0 receives an evidence-backed attempt record, including downloaded-byte evidence for applicable publications and permanent incident dispositions. Apply the same attempt rules to later observations. Verification reruns append observations rather than replacing an attempt state, and stale "unauthorized" sentences are corrected to current release truth. | Release Owner | `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md`; REL-LEDGER-1 schema/classifier acceptance; REL-LEDGER-2 backfill evidence | Open. v4.1.1 awaits owner sign-off; v4.2.0 through v6.3.0 (eighteen tags) have no rows, and NC-36 records v4.5.0 through v6.3.0 (including post-2026-11-19 legacy releases v6.0.1–v6.3.0; `PUBLISHED_BASELINE_VERSION = "6.2.0"`), which were published after the 2026-09-09 halt adoption without a recorded exception or re-enable decision; the ledger state model is not yet accepted. |
| G-2 GOV-1 provenance and external seam | One table, the [identity register](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#2-dependency-governance-mechanism-moved-from-nfr-13--7--d-11), separates five identities. (1) The owner-accepted BUILD-REL-1 lineage anchor `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a`. (2) The Release, CI and post-release execution pins, each cited by the authority named in the identity register with a dated snapshot. (3) The Builds catalog gitlink, read with `git ls-tree`, with a dated snapshot. (4) The exact Builds actions revision to be owner-accepted for the FrontComposer-owned protected publisher (EXT-BUILDS-1). The authorized policy also binds the two FrontComposer workflow blobs and their reachable actions. (5) Evidence-bound candidate identities. The implementation nonconformance register is closed or carries owner-accepted dispositions; authenticated Release and Release-Evidence run IDs prove the AD-13/AD-15 path; Architecture and the Release Owner accept the selected Builds contract; the GOV-1 sprint action closes, and the Product Owner and Release Owner approve the exact reconciled source set through GOV-ACCEPT-2. Missing proof cannot satisfy this evidence gate. | Architecture + Release Owner | `_bmad-output/planning-artifacts/prd-addendum-2026-09-08.md` identity register; `.github/workflows/release.yml`; `.github/workflows/release-publish.yml`; `.github/workflows/ci.yml`; `.github/workflows/release-evidence.yml`; `eng/dependency-graph-policy.json`; `_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/nonconformance-register-2026-09-08.md`; authenticated run coordinates; passing GOV-1 revalidation; dated GOV-ACCEPT-2 receipt | Open. The graph/catalog core is implemented. GOV-SRC-1 completed its dated source reconciliation on November 16. The November 19 target still requires acceptance and delayed activation of an exact Builds actions revision, GOV-B/GOV-E implementation, authenticated proof and separate GOV-ACCEPT-2 approval of the reconciled source digests. For Story 17.12, reproduce the current nine digests from the reviewed commit before the Product Owner and Release Owner record their decision. [Story 17.1 current source digests](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-after-the-2026-11-29-readiness-reconciliation) |
| G-3 EventStore runtime identity | Keep main, dispatch and checkout at the exact tested FrontComposer commit T. Record its EventStore and Builds gitlinks, per-consumer source/package selection, and catalog package version. Capture passing Gate 2c provider verification and `epic9-live-acceptance` from the same attempt, overall Quality and independent push CI/Quality for T. Under the [November 16 record-storage decision](#approved-g-3-candidate-identity-and-record-storage--2026-11-16), store the owning story/spec capture and three named migration decisions on a separately authorized, durable record ref in the same repository while main stays at T. | EventStore maintainer, FrontComposer maintainer and Release Owner. Product and Architecture own any conditional transfer under OI-18. | Reachable candidate-specific records and CI links, three approving receipts, and final Release Owner comparison within the approved window. | **Open.** The preflight for the November 17 slot at `ffb75718` stopped at a CiCd-owned prerequisite. On November 29 the named owners accepted hosted dependency recovery and the consumed Story 16.3 policy transition was retired at `2abe157d`; subsequently, commit `49d7a9f7` staged the active Platform/Builds `consumer_projection_transition` currently present in `eng/dependency-graph-policy.json` (keeping the latest `Hexalith.Builds` version). Story 16.3 still needs the separate mutation disposition and a newly authorized preflight, then timely exact-candidate Story 16.1 evidence, three migration decisions and the final Release Owner comparison. [Story 16.3 hosted recovery and policy retirement](../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#hosted-recovery-acceptance-and-policy-retirement--2026-11-29) |
| G-6 Named adopter bootstrap proof | Hexalith.Tenants boots through the documented three-call path and renders at least one generated projection and one generated command; the evidence file has a date and candidate SHA. If Product selects Parties as the substitute adopter under D-7, Parties must produce the same proof. Choosing to hold the milestone records why this gate remains open; it does not close it. | Product Owner + selected adopter maintainer | ADOPT-KIT-1; external EXT-ADOPTER-1 evidence at `references/Hexalith.Tenants/_bmad-output/implementation-artifacts/tests/tenants-bootstrap-acceptance.md` and `references/Hexalith.Tenants/_bmad-output/implementation-artifacts/tests/tenants-bootstrap-acceptance.json`; Product decision `_bmad-output/initiative-frontcomposer/legacy-evidence/tests/tenants-g6-product-decision-2026-09-26.md` | Closed 2026-09-26 by explicit Product Owner review of the 2026-09-25 independent Tenants run against candidate `05d122005d328ec8f15ecd276058be29730288c2`. The four candidate package identities and archive hashes, runtime identity, Tenants-generated projection and command renders, negative bootstrap checks, and redaction were reviewed. D-7 was not invoked. |
| G-7 MCP leak/oracle audit and acceptance | The SM-4 suite exists as a named Governance-lane test class and covers: byte-identical hidden-vs-absent shapes per caller for tools; list-vs-call and skill-vs-projection oracles; an unregistered resource URI through SDK dispatch; the non-Development ban on `AllowAll*` gates; and endpoint authentication on `MapFrontComposerMcp`. A security reviewer distinct from the PRD author records OI-2's disposition of every remaining disclosure/oracle residual after any gated-list change; implementation evidence cannot substitute for that independent acceptance. Timing side channels are out of scope (FR-19). | Security reviewer distinct from the author + Framework maintainer | MCP-SEC-1 production enforcement; MCP-SEC-2 negative/audit evidence; independent MCP-APP-1 sign-off | Closed 2026-09-26 for v2 candidate manifest `942847d17eee54061bb9b7f7bde254b361abf802dbdb70ce21c460136c5aa00b`; independent signoff: `_bmad-output/initiative-frontcomposer/tickets/epic-ai-integrators-expose-domain-operations-safely/legacy-evidence/tests/mcp-g7-security-review-2026-09-26.md`. Host deployment remains separately owned. |
| G-8 GOV-1 publication-safety conformance | Product/Architecture/Release accept the spine's adopted AD-19 boundary: a secretless, read-only builder produces one authenticated run-bound publication-candidate artifact and FrontComposer’s distinct protected `release-publish.yml` job runs the authorized, revision-pinned Builds actions, treats packages as data, executes only pinned owner-controlled code, and never checks out or executes candidate source. Candidate-controlled code receives no publication secret, write scope, OIDC/attestation authority, or signing material. Canonical `../architecture-frontcomposer/architecture-frontcomposer.md`, FC-DEP-1, the GOV-1 story, and the G2 request remain aligned with the spine. The exact spine-defined GOV-1 split implementation gate accepts `frontcomposer.gov1-split-conformance.v1` only after all closure rows, authenticated runs/checks, five review lenses, and the spine's owner-count approval protocol pass (one unchanged protected-main PR with the sole Release Owner's GitHub-verified approval commit when the active policy names one Release Owner, or an unchanged evidence PR with an independent Release Owner review followed by a distinct approval-projection PR when it names two or more Release Owners). | Architecture + Release Owner + Product Owner | EXT-BUILDS-1; GOV-B through GOV-I; GOV-J unchanged-candidate review; GOV-ACCEPT-1/2; adopted AD-19 spine and canonical conformance packet | Open. The November 19 design selects FrontComposer’s protected OIDC workflow and exact Builds actions. The active implementation still runs candidate code (NC-34). The literal-false stop was confirmed on November 19 at 09:36/09:40 UTC (NC-35 at those times), after which four additional legacy release tags (`v6.0.1`, `v6.1.0`, `v6.2.0`, `v6.3.0`; `PUBLISHED_BASELINE_VERSION = "6.2.0"`) were published without a recorded exception or re-enable decision; all post-halt legacy publications (`v4.5.0` through `v6.3.0`; 18 missing tags total from `v4.2.0` through `v6.3.0`) retain NC-36 dispositions, and a fresh authenticated NC-35 literal-`false` readback is required before G-8 qualification while keeping the latest `Hexalith.Builds` revision. GOV-I is in review after the November 17 tabletop and November 29 replacement runbook approval. Remaining obligations include EXT-BUILDS-1, split implementation, verified incident preservation, independent conformance evidence and GOV-ACCEPT-1/2. Release re-enable is a separate Release Owner decision after conformance and the runbook prerequisites are satisfied. [November 29 runbook approval](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#revised-runbook-approval-and-verification-confirmation--2026-11-29) [November 19 GOV-1 amendment](../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#frontcomposer-trusted-publishing-amendment--2026-11-19) |

**Approval gates**

| Gate | Pass condition | Approver | Must cite | State (2026-09-22 unless a newer inline date is stated) |
| --- | --- | --- | --- | --- |
| G-4 Product re-approval | Product records a dated D-9 amendment approving the exact PRD and addendum SHA-256 pair after the remaining OI-4, OI-16, and OI-19 prerequisites close (OI-10 documentation is complete) and a refreshed synthesized postfix reviewer gate has no unresolved Critical/High finding. Any later digest change requires a fresh gate report. | Product Owner | FLUENT-APP-1; UX-A through UX-F including focused OI-16 evidence from [Story 17.17](../archive-v6/epics.md#story-1717-i-fix-navigation-status-labels-and-pending-command-text) and terminal-disconnection evidence (SS-50/AM-32) from [Story 17.18](../archive-v6/epics.md#story-1718-i-show-terminal-projection-disconnection-truthfully); DOC-A through DOC-C; refreshed digest-bound review packet; final PRD-APP-1 | Open. OI-10 has implementation evidence from [Story 15.4](../archive-v6/build-records/spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md). OI-4 still requires a dated decision for Fluent 5.1.0 GA, and the other listed prerequisites and Product re-approval remain outstanding. |
| G-5 Epic 9 acceptance | Product records E9-APP-1 acceptance of the Story 9.8 proof packet as composed/live FC-NIP evidence. Epic 9 delivery and E9-AI-1…E9-AI-6 are closed independently of this approval. | Product Owner | `_bmad-output/initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/legacy-evidence/tests/9-8-live-acceptance.md` at `4e9b2423c228d0f940884389ecf0bd90f0d4264b`; [Story 13.8 Product decision](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md#product-decision-receipt) | Closed 2026-10-20 by Administrator, the requesting Product Owner, accepting historical candidate `7a5737630611b4d54b0180a3fa4c9c4ccd23a28c` with its stated limitations and checksum-bound archive. Stories 9.1–9.8 and the retrospective remain done; G-4 and other approvals remain open. |

**G-3 qualification window.** Before qualification, arrange an authorized window of at most 24 hours, a durable same-repository record ref, and coordination with all active main writers and the workspace automation owner. Start the window immediately before the separate seal push. Capture the exact candidate within two hours of the last required successful step of the same Quality attempt, capped by the end of the window. Record the three migration decisions and final Release Owner comparison within the window. Decision, drift, an urgent fix or the deadline ends the hold. The Release Owner, with Architect involvement, records a disposition within four working hours of drift, missing authority, failed qualification, timeout or a latest-main lineage conflict. The disposition schedules one fresh attempt, rejects the attempt with corrective work, or requests an explicit planning amendment. The [November 15 scheduling rule](#approved-g-3--d-12-planning-resolution--2026-11-15) and [November 16 record-storage decision](#approved-g-3-candidate-identity-and-record-storage--2026-11-16) supply the governing details.

## 1. Vision

Hexalith.FrontComposer is the Hexalith Blazor Front Shell: a .NET framework that turns annotated domain read models and commands into an operations-ready Blazor UI and provides descriptors and developer tooling for inspection, migration, and testing. FrontComposer supports its compiler CLI as local developer tooling. Its MCP host serves existing consumers pending joint retirement with the Projects plug-in. `Hexalith.McpCli` owns the target agent-facing presentation.

The product bet is that domain teams should describe their operational surface once, in code, then get consistent human and AI access paths without hand-building every admin shell. FrontComposer makes the domain type the source of truth and uses source generation, schema fingerprints, and strict governance tests to keep UI, lifecycle state, MCP descriptors, and tooling aligned.

The v1.0 readiness milestone commits to two outcomes: a **developer framework that is safe to package, consume, test, customize, and evolve** and an **operations shell an operator can trust**. In that shell, fresh rows are marked only from real command outcomes, projection freshness recovers after transport failure, and command state never overstates what the backend confirmed. Epics 9–11 delivered the runtime remediation baseline, but the 2026-09-09 validation reopened release-safety conformance and UX handoff completeness. The remaining work is listed in §0.1: release architecture, implementation, evidence, and ownership under G-1/G-2/G-8; EventStore provenance reconciliation under G-3; and Product re-approval under G-4. G-5 closed on 2026-10-20 through the [Story 13.8 Product decision](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md#product-decision-receipt); G-7 closed on the exact 2026-09-26 MCP candidate.

## 2. Target Users

### 2.1 Primary Users

- **Adopter developer** — a developer on a Hexalith domain module such as Tenants, Parties, or future domain packages who wants an admin/operations shell without writing bespoke Blazor scaffolding.
- **Operator** — an authenticated admin or support user who needs to browse projections, understand status, and execute commands safely.
- **AI-agent integrator** — a maintainer exposing the same domain command/projection surface to MCP clients with fail-closed security.
- **Framework maintainer** — a FrontComposer contributor evolving the generator, Shell, local compiler CLI, Testing package, and public contracts, and maintaining the safety and continuity of the legacy MCP host.
- **Release owner** — a maintainer responsible for governed release operation, NuGet package quality, public API baselines, docs validation, credentials, incident containment, and evidence artifacts.

### 2.2 Jobs To Be Done

- Stand up a domain operations shell from annotated C# types and a small DI bootstrap sequence.
- Browse live projection data with accessible, filterable, and status-rich UI, and know whether a row is fresh and whether the read model is current.
- Submit commands with lifecycle feedback, confirmation, authorization, and concurrency safeguards.
- Expose generated commands and projections to AI agents without leaking tenant, auth, or schema details.
- Inspect generated output, detect drift, migrate across version edges, and test generated UI in downstream packages.
- Preserve package, public API, and release quality under strict warnings, governance tests, and evidence-classified NuGet publication.

### 2.3 Non-Users (v1)

- Teams looking for a generic no-code CRUD builder or a non-Hexalith admin-template marketplace.
- Teams not using .NET, Blazor, Fluent UI, or the Hexalith EventStore-style command/query model.
- Consumer-facing product teams needing highly bespoke marketing or transactional UX rather than operations/admin workflows.
- Mobile-native, desktop-native, or hardware clients.

### 2.4 Key User Journeys

All six journeys describe delivered baseline behaviour; this PRD adds no new journey. Named non-goals inside a journey are called out where they matter.

- **UJ-1. Nina boots a domain shell from annotated types.** Nina is adding an operations UI for a Hexalith domain module. She annotates projection and command types, calls `AddHexalithFrontComposerQuickstart()`, `AddHexalithDomain<TMarker>()`, and `AddHexalithEventStore(...)`, then renders `<FrontComposerShell>@Body</FrontComposerShell>`. The shell starts, generated registrations populate navigation, and the empty state is useful even before domain data exists. **Edge case:** if bootstrap calls are missing or misordered, startup fails fast with a named error instead of failing at first render.

- **UJ-2. Marc investigates a live projection.** Marc, an operator, opens the shell home page and sees Modules ordered by urgency (ready modules first, then by descending actionable count, then by name). He opens a Module, lands on its default Module Tab, switches to a projection through the flyout, filters the Fluent DataGrid, and expands a row detail. He sees loading, empty, stale, reconnecting, fallback-polling, slow-query, and max-items states without losing accessibility context, and a fresh-row indicator appears on rows his own recent commands materially changed. The value lands when Marc can identify the relevant row and trust whether the read model is current. **Non-goal:** commands whose target key is allocated server-side (create-style commands without a declared target) produce no fresh-row marker in v1.0 (FR-13, DW-679). **Edge case:** if his tenant context is missing, the shell fails closed with an explicit state rather than showing empty-looking data.

- **UJ-3. Marc executes a command safely.** Marc opens a generated command form, sees only editable fields, confirms destructive intent when required, submits, and follows the command through Submitting, Acknowledged, Syncing, and a terminal or degraded landing: Confirmed, Rejected, IdempotentConfirmed, NeedsReview, Warning, or Degraded. The value lands when the UI distinguishes accepted command transport from projection-confirmed outcome, and a stalled confirmation becomes Degraded after the documented budget instead of spinning.

- **UJ-4. Ravi exposes the domain surface to an AI agent.** For the historical compatibility flow, Ravi hosts the MCP server behind host authentication, registers tenant and resource visibility gates, and allows an agent to discover visible generated tools and projection resources. The agent can call commands only after admission, schema negotiation, argument validation, and server-side injection of controlled fields, and can follow lifecycle across requests through `frontcomposer.lifecycle.subscribe`. **Edge case:** host authentication challenges unauthenticated HTTP requests; in-handler auth, tenant, and hidden-tool failures collapse to the opaque public shapes in FR-19, so a caller cannot tell "hidden" from "absent" for tools. **Non-goal:** the resource catalog (`resources/list`) is static and not tenant-filtered; FR-19 states exactly what it discloses.

- **UJ-5. Camille preserves generator/runtime compatibility.** Camille changes a generator contract. She updates diagnostics, generated-output snapshots, schema fingerprints, public API baselines, and CLI inspect/migrate behavior. The value lands when drift is detected intentionally and consumers get a clear migration path rather than silent mismatch.

- **UJ-6. Sophie tests a generated consumer experience.** Sophie writes bUnit tests using the Testing package host, deterministic fakes, evidence recorders, and assertion helpers, and simulates command success, rejection, timeout/stall, authorization denial, and paging/filter/sort so Tenants can test realistic failure UX (FR-22).

## 3. Glossary

- **Annotated Domain Type** — a C# type marked with FrontComposer attributes such as `[Projection]`, `[Command]`, or `[BoundedContext]`.
- **Projection** — a read-model type annotated for generated browsing UI and MCP resource exposure.
- **ProjectionRole** — the `[ProjectionRole]` attribute value (`ActionQueue`, `StatusOverview`, `DetailRecord`, `Timeline`, or `Dashboard`) selects the generated view shape and its Loading/Empty/Data rendering.
- **Bounded Context** — the adopter/generator noun for the domain boundary that owns related projections and commands. Operators see it as a **Module**; command routes keep `{BoundedContext}` as a technical segment, not a chrome label.
- **Module** — the operator-facing workspace for one bounded context. A module owns one primary shell entry and exposes its views as module tabs.
- **Module Tab** — a primary view inside a module, encoded by the canonical route `/{module}/{tab}`. The default tab is named after the module plural label (fallback `Overview`), and `/{module}` is an alias for `/{module}/{default}`.
- **Projection Flyout** — secondary navigation that exposes projections without replacing the module workspace; flyout links resolve to `/{module}/{tab}`.
- **Urgency ordering** — home-directory sort: ready modules first, then descending actionable badge count, then module name (ordinal).
- **Command** — an operation type annotated for generated command form, lifecycle state, registration, and MCP tool exposure.
- **Command Target Identity** — the immutable scoped row identity captured before dispatch. `[CommandTarget]` declares the command-to-projection relationship and a typed `ICommandTargetIdentityProvider<TCommand>` or `SameAsSource` resolves that declared target. FR-13 and FR-26 govern its use for automatic fresh-row marking. [FC-NIP composition invariants](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#3-fc-nip-composition-invariants-supporting-fr-13--fr-26)
- **Source Generator** — `Hexalith.FrontComposer.SourceTools`, the Roslyn incremental generator that emits FrontComposer artifacts.
- **Generated Output** — files emitted under `obj/{Config}/{TFM}/generated/HexalithFrontComposer/`; the path is a public contract with the compatibility window stated in §11.
- **Domain Manifest** — generated registration data that describes a bounded context's projections, commands, routes, policies, and MCP descriptors.
- **FrontComposer Shell** — the Blazor runtime frame that composes navigation, layout, projection views, command forms, settings, lifecycle status, and EventStore clients.
- **EventStore** — Hexalith.EventStore, the command/query/projection backend the Shell talks to over HTTP and SignalR; its runtime identity is governed by D-12.
- **Legacy MCP Surface** — retained compatibility tools and resources generated from the same domain descriptors as the human UI.
- **Opaque Failure Token** — the fixed public shape an MCP failure collapses to (`unknown_tool`, `unknown_resource`, `Request failed.`, empty `tools/list`); the exact scope of the guarantee is FR-19.
- **Schema Fingerprint** — deterministic SHA-256 identity over contract material that binds producer and consumers; algorithms are named in §11.
- **Drift Baseline** — checked-in snapshot used to detect generated contract drift.
- **Command Lifecycle** — the operator-visible path from Idle through dispatch and acknowledgement to authoritative confirmation or rejection, review, or the local unconfirmed terminal outcome `DegradedExhausted`. FR-15 defines both the interim `Degraded` state and the independent local deadline.
- **Pre-accept failure / accepted correlation recovery** — FR-14 preserves input on retryable failures before acceptance. FR-15 permits one configured recovery request when an accepted response has unreadable correlation data, using the original message identity and payload.
- **Pending Command** — bounded local state for accepted commands awaiting projection evidence or terminal status. The `MaxPendingCommandEntries` default is 100. NFR-9 records the supported bounds.
- **Customization Levels** — Level-2 projection templates, Level-3 field slots, Level-4 full-view overrides (FR-5).
- **FC-LYT / FC-A11Y / FC-L10N / FC-DOC / FC-CMD / FC-CNC / FC-NIP / FC-IA-1** — the confirmed contracts for layout, accessibility, localization ownership, component docs, command lifecycle, one-at-a-time execution, new-item producer, and Module/Tab information architecture.
- **Fluent UI v5 Policy** — project-wide requirement to use FrontComposer or Fluent UI Blazor v5 components and Fluent 2 tokens for interactive UI.
- **Governed Release** — the target D-16/G-8 release contract: a secretless, read-only candidate builder hands one authenticated run-bound artifact to a distinct protected publisher that executes only pinned owner-controlled code and treats candidate packages as data. Exact-SHA dispatch, protected-environment approval, or manifest classification alone does not satisfy this term.
- **Publication Authorization** — permission to publish one exact candidate under the D-16/G-8 privilege boundary, including a valid classified manifest and protected approval; distinct from document approval (D-9), post-publication audit, and the readiness milestone (§0.1).
- **REL-1…REL-5 / REL-AI-1 / GOV-1 / BUILD-REL-1** — release-governance work items: REL-* are delivery history for the earlier model, REL-AI-1 is post-publication ledger observation, GOV-1 owns dependency provenance and publication-safety architecture, and BUILD-REL-1 is the upstream Hexalith.Builds contract being amended for the G-8 boundary.
- **H1–H12 / M-series** — finding IDs of `_bmad-output/project-docs/architecture-quality-review-2026-07-04.md`.
- **AD-n** — architecture decisions of the GOV-1 spine, `_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md` (AD-13 CI handoff, AD-15 Release handoff, AD-16 upstream Builds seam).
- **DW-n** — rows of `_bmad-output/initiative-frontcomposer/deferred-work.md`.
- **E9-AI-n** — Epic 9 action items in `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`.
- **G-n / OI-n / D-n / SM-n** — this document's gates (§0.1), open items (§12.2), decisions (§12), and success metrics (§9). All identifier families in this PRD, including SM numbering, are frozen for cross-reference; new entries are appended, never renumbered.

## 4. Product Form Factor

FrontComposer is a developer product distributed as NuGet packages and a `frontcomposer` .NET tool. Candidates are published unsigned by the author and repository-signed by NuGet.org; author signing and RFC 3161 timestamping are deliberately not release requirements (REL-5, 2026-08-04). It includes a source-generator/analyzer, Blazor component library, legacy MCP host library, supported local compiler CLI, Testing package, and documentation/skill corpus. It is not a hosted SaaS. The `Hexalith.FrontComposer.UI` sample host and `Hexalith.FrontComposer.AppHost` Aspire host are reference/e2e hosts and are never published product artifacts. [ASSUMPTION A3: the UI sample host may be built as a local container image for e2e lanes only; no FrontComposer-owned image is published to a registry. Confirmation is OI-9.]

The readiness milestone is judged by package-consumer safety **and** by a named Hexalith domain-module adoption (Tenants, G-6), not by a public web launch funnel.

**2026-11-19 credential design.** The selected design keeps the protected publisher in FrontComposer. G-8 still requires acceptance of the exact Builds actions revision, the owner receipts and conformance evidence. [GOV-1 amendment](../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#frontcomposer-trusted-publishing-amendment--2026-11-19)

## 5. Features And Functional Requirements

### 5.0 Requirement Status Map

Status labels are part of each requirement's downstream contract. Three tables, three meanings.

**Table A — requirements mapped to readiness gates.** Section 0.1 gives the owner, evidence and decision for each gate.

| Requirement or metric | Gate | Acceptance condition or recorded decision |
| --- | --- | --- |
| FR-24 release safety, ledger, and provenance | G-1, G-2, G-8 | The append-only attempt ledger is complete; authenticated provenance is accepted; candidate code is isolated from publication authority; and GOV-1 architecture plus implementation pass revalidation. |
| FR-29.7 EventStore identity | G-3 | The Release Owner verifies the exact qualified candidate and its three durable migration approvals under D-12. |
| SM-1 adoption proof (for FR-1, FR-2, FR-7, FR-8) | G-6 | Closed September 26 for the Tenants run on candidate `05d12200`. Product accepted the bootstrap evidence in §0.1. |
| SM-4 audit and FR-19 host-enforcement consequences | G-7 | Closed September 26 for the v2 candidate manifest in §0.1. The independent reviewer accepted the framework audit and OI-2 disposition. Each deployment owns its host controls. |
| FR-8, FR-10–FR-16, FR-22, FR-23 UX deltas and SM-6 | G-4 through OI-16 | The 2026-09-09 focus, announcement, validation/rejection, state, responsive-accessibility, component/source, testing, and evidence obligations are implemented and pass UX revalidation. The previously delivered runtime baseline remains intact. |
| D-9 and UX-contract approvals | G-4 | Dated approval records exist; OI-10 documentation is complete. OI-4, OI-16, OI-19, and the digest-bound postfix reviewer gate must close before dated D-9 re-approval. D-4/G-5 Product acceptance is recorded separately in the [Story 13.8 Product decision](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md#product-decision-receipt) (2026-10-20). |

**Table B — regression baselines.** Delivered; the Framework maintainer verifies no regression on every release.

| FR | Note |
| --- | --- |
| FR-1 to FR-12 | Generated projection, shell, grid, freshness, and realtime runtime baseline (FR-12 bounds in NFR-8). The 2026-09-09 UX deltas to FR-8/FR-10–FR-12 are Table A work. |
| FR-13 | Complete: Stories 9.3–9.8 done; live proof 2026-08-27 on candidate `7a573763`. Residuals and the DW-679 non-goal in FR-13/D-4. |
| FR-14 to FR-19a | Command lifecycle and MCP runtime baseline, including cross-request lifecycle (Story 11.3). FR-19 framework protections are a regression baseline following G-7 acceptance for the reviewed candidate. The FR-14–FR-16 UX changes still depend on G-4/OI-16. |
| FR-20 to FR-23 | Supported local compiler CLI, Testing, and documentation baseline. FR-22/FR-23 UX assertion and semantic-documentation deltas are Table A work. |
| FR-25 | Public contracts, incl. `AnalysisMode=Recommended` active since 2026-08-08 (Story 11.23). |
| FR-26 | Complete with FR-13. |
| FR-29.1 to FR-29.6 | Architecture-review defect classes closed by Stories 11.1–11.5, 11.7, 11.8, 11.11–11.19 and PR #48. |
| FR-30 | Shell tenant scope. |

**Table C — closed decision records.** Retained for traceability; nothing in them re-enters the queue.

| FR | Record |
| --- | --- |
| FR-27 | Epic 10 tooling-governance follow-through, incl. HFCM9002 decision (D-15). |
| FR-28 | Epic 11 route-contract (Story 11.0) and Contracts split (Story 11.8) decisions. |

### 5.1 Source Generation And Contract Vocabulary

**Description:** Adopter developers write Annotated Domain Types. The Source Generator emits Blazor views, command forms, Fluxor state, DI registrations, MCP manifests, diagnostics, and drift material. Generated Output is not hand-edited.

#### FR-1: Generate projection artifacts

For each valid `[Projection]` type, the Source Generator must emit a projection view, Fluxor feature/actions/reducers, and registration artifacts.

**Consequences:**
- A valid projection produces the five-file set `{T}.g.razor.cs`, `{T}Feature.g.cs`, `{T}Actions.g.cs`, `{T}Reducers.g.cs`, `{T}Registration.g.cs` under the public Generated Output path.
- A non-`partial` projection produces HFC1003 and fails under warnings-as-errors.
- Generated projection views handle Loading, Empty, and Data states according to `ProjectionRole`.

#### FR-2: Generate command artifacts

For each valid `[Command]` type, the Source Generator must emit command form, lifecycle, renderer, registration, subscriber, bridge, and optional full-page route artifacts.

**Consequences:**
- A generated form must be able to construct the command with zero arguments. A public parameterless constructor or a public constructor whose parameters all have explicit defaults qualifies. For example, a sole public constructor taking an optional string with an explicit default qualifies. A sole public constructor taking a required string triggers HFC1009. [Command parser](../../../src/Hexalith.FrontComposer.SourceTools/Parsing/CommandParser.cs)
- A command missing `MessageId` fails with HFC1006.
- Full-page density emits a route host; inline and compact densities do not.
- An invalid `[CommandTarget]` declaration fails with HFC1005 (invalid attribute argument); no separate diagnostic ID was allocated for the FC-NIP successor.

#### FR-3: Honor the attribute vocabulary

FrontComposer must support the documented vocabulary: projection roles, bounded contexts, badges, column priority, field groups, empty-state CTA, destructive confirmation, policy requirements, derived fields, icons, relative time, currency, display metadata, defaults, projection templates, and command target declarations.

**Consequences:**
- Projection roles and templates select the generated view shape; bounded-context metadata selects the operator Module, route family, and registration boundary; column priority determines responsive retention.
- Badges, icons, relative time, currency, and display metadata produce localized semantic text and status cues that do not rely on color alone. Field groups, defaults, derived/server-controlled fields, destructive confirmation, and policy requirements determine form grouping, editability, validation, and guards. Empty-state CTA metadata produces a valid authorized action or no action. Command-target declarations feed FR-13 identity resolution.
- The versioned vocabulary-to-behavior matrix in Addendum §4.5 is the extractable acceptance surface for each attribute family; changes update that matrix, the diagnostic registry, generated snapshots, and public documentation together.
- Unsupported or invalid attribute use emits the HFC diagnostic governed by `docs/diagnostics/diagnostic-registry.json`, the executable diagnostic authority. Allocated bands are `HFC0001–HFC0999` Contracts, `HFC1000–HFC1999` SourceTools, `HFC2000–HFC2999` Shell, `HFC3000–HFC3999` EventStore, `HFC4000–HFC4999` MCP, and `HFC5000–HFC5999` Aspire; migration tooling uses the separately governed `HFCM9xxx` family. Registry-approved cross-package exceptions such as `HFC1601` remain explicit.

#### FR-4: Apply the command density rule

Command form density is determined by non-derivable property count: `Inline` for 0-1, `CompactInline` for 2-4, and `FullPage` for 5 or more.

**Consequences:**
- Derivable fields such as `MessageId`, `CorrelationId`, `TenantId`, `UserId`, timestamps, and `[DerivedFrom]` fields are excluded from the count.
- Density behavior is covered by generator tests and snapshots.
- Density thresholds are changed only through an explicit story/ADR.

#### FR-5: Support safe customization levels

Adopters can override generated projection UI through Level-2 templates, Level-3 field slots, and Level-4 full-view overrides.

**Consequences:**
- Resolution order is deterministic: Level 4, then Level 2, then generated default.
- Level 3 slots compose only when the selected body delegates to generated field/row/section/default renderers.
- HFC1050-HFC1055 cover statically inspectable override accessibility risks.
- Runtime mismatch panels are development-only under DEBUG and `IsDevelopment()`.

#### FR-6: Detect schema and generated-output drift

FrontComposer must bind producer and consumers through Schema Fingerprints and opt-in drift baselines.

**Consequences:**
- Drift detection compares current generated material to checked-in baseline `AdditionalText` files.
- Structural drift emits HFC1065; metadata drift emits HFC1066; baseline validity problems emit HFC1060–HFC1064 and HFC1067–HFC1069.
- Canonical schema material is deterministic and bounded by the drift-baseline size and truncation limits enforced by HFC1063/HFC1068; encoder, sentinel, comparer, and baseline identity are load-bearing.

### 5.2 Shell Adoption And Runtime Frame

**Description:** Adopter apps use the FrontComposer Shell as the operations frame. The shell provides layout, navigation, settings, theme/density persistence, account controls, EventStore clients, and generated content hosting.

#### FR-7: Provide validated DI bootstrap

Adopter apps can wire FrontComposer through `AddHexalithFrontComposerQuickstart()`, optional `AddHexalithDomain<TMarker>()`, and `AddHexalithEventStore(...)`.

**Consequences:**
- Missing foundational quickstart or misordered calls fail at startup with a named error.
- Empty-shell operation is valid when no domain registrations are present.
- Scoped auth, storage, effects, and tenant accessors must not be captured by singleton services.

#### FR-8: Render the shell frame

The FrontComposer Shell must render a complete Blazor application frame with Fluent layout, skip links, providers, header, navigation, content, footer, and keyboard shortcuts.

**Consequences:**
- Adopter layout can reduce to `<FrontComposerShell>@Body</FrontComposerShell>`.
- `Ctrl+,` opens settings, `Ctrl+K` opens the command palette, and `/` focuses page search where that shortcut is enabled.
- The framework-owned account menu is always rendered so adopter header customization cannot remove auth access.
- The hamburger toggle is always visible; on desktop it switches the navigation rail between labelled and icon-only modes.
- Shell chrome follows the Aspire-dashboard language: neutral chrome, accent as thread, compact density, sticky grid headers, lightweight status icons (details in the addendum).
- Successful client-side route activation focuses the route-level `h1`; failed navigation preserves a usable focus location and announces the failure.
- At 320 CSS-pixel reflow and 400% zoom, with resilient text spacing, generated shell surfaces preserve meaning and operation, keep focus unobscured, and meet WCAG 2.2 AA target-size requirements subject to the standard's exceptions.

#### FR-9: Manage layout, theme, density, and localized shell strings

The Shell must provide FC-LYT layout modes, shell-owned localized strings, and persisted theme/density preferences.

**Consequences:**
- Full-width is the default layout; constrained layout caps content at a `75rem` max measure.
- Settings changes persist through `IStorageService` up to the configured `LocalStorageMaxEntries` cap (default 500, supported range 50–10,000) and update `data-fc-density`. Compact projection grids use the exact `32px` row metric from `DataGridDensityMetrics`.
- Shell chrome strings resolve from shell resources; domain strings remain host/domain-owned with no shell fallback.

### 5.3 Projection Operations Experience

**Description:** Operators browse generated projection pages with registry-driven discovery, Fluent DataGrid behavior, accessible status and detail states, and EventStore-backed query/realtime updates.

#### FR-10: Provide registry-driven discovery

The Shell must generate navigation, home directory cards, command palette entries, projection routes, badges, and counts from Domain Manifest data.

**Consequences:**
- Each bounded context appears to operators as one Module with one primary shell entry and one required default Module Tab; primary tab routes use `/{module}/{tab}`.
- The default tab is named after the module plural label (fallback `Overview`); `/{module}` renders the default tab.
- Projection flyouts are secondary navigation, resolve to `/{module}/{tab}`, and never create a new top-level entry.
- Navigation keeps exactly one active item.
- Home directory supports progressive empty/loading/data states and urgency ordering (ready first, then descending actionable count, then name).
- Command palette search is keyboard-accessible, authorization-aware, and debounced at `150` ms.
- Generated command activation uses `/commands/{BoundedContext}/{CommandTypeName}`.
- Keyboard tab selection keeps focus on the active tab while its labelled tabpanel changes. Palette activation that navigates lands on the route heading; closing a palette or dialog returns focus to its invoker.

#### FR-11: Render projection grids and states

Generated projection pages must provide filtering, empty/loading states, status indicators, expand-in-row details, column prioritization, slow-query notices, and max-items notices.

**Consequences:**
- Column filters are debounced and resettable.
- Row detail regions remain accessible and announce filter-hidden expanded rows; live regions are used only where the state change is useful and non-noisy.
- Projections with more than 15 columns activate column prioritization.
- The projection state set includes Loading, Empty, Data, Stale, Reconnecting, Disconnected, FallbackPolling, SlowQuery (default `SlowQueryThresholdMs=2_000`), and MaxItems (at the configured `MaxUnfilteredItems` cap, default 10,000, with the default server-side virtualization threshold of 500 rows). Each state is operator-visible and accessible.
- Each state has defined entry evidence, user-visible meaning, permitted actions, recovery/timeout behavior, announcement behavior, and terminal/non-terminal classification in the state-by-surface acceptance matrix.
- Meaningful transitions are announced once through the appropriate polite status channel, deduplicated by operation/entity and state, with rapid intermediate progress coalesced and polling/retry ticks suppressed.
- Status values render as semantic icon-plus-text affordances with tooltip and `aria-label` support; color is never the only signal.

#### FR-12: Maintain projection freshness and realtime behavior

The Shell must query EventStore over HTTP, subscribe to projection changes over SignalR, and surface reconnect, disconnection, and reconciliation states.

**Consequences:**
- Operators can see reconnect and disconnection states and, when enabled and active, fallback polling.
- Reconnecting, fallback, recovery, and terminal freshness transitions follow FR-11's deduplicated announcement contract; repeated retry/poll ticks are silent.
- Projection updates do not treat SignalR nudges as proof of command success.
- During SignalR reconnect, the Shell retries without an attempt limit using jittered exponential backoff capped at `30_000` ms. After reconnect, it rejoins active groups, resumes the live subscription, and shows a reconnected notice for `3_000` ms.
- With a positive polling interval, the Shell polls while disconnected at the configured interval (default `15` s) up to `MaxProjectionFallbackPollingLanes` (default 8, supported range 1–100). On terminal hub close, an active subscription with fallback polling available triggers automatic restart and rejoin, with a `10` s timeout per restart attempt.
- With `ProjectionFallbackPollingIntervalSeconds = 0`, terminal hub close ends the automatic recovery path in `Disconnected` with zero fallback polls and zero automatic restarts. Expose that live updates are unavailable and permit safe reading or manual refresh where supported. Announce the state once per connection epoch through the polite status channel. [UX-SS-1](../ux-frontcomposer/ux-frontcomposer.md#ux-ss-1---state-by-surface-acceptance-matrix) · [Story 11.2 acceptance](../tickets/epic-release-readiness-remediation-program/tickets/story-projection-realtime-resilience-plan.md#tasks--acceptance)

#### FR-13: Mark fresh rows only through FC-NIP

The product must not infer row-level fresh indicators from projection nudges that lack row identity. FC-NIP owns the row identity payload and producer wiring.

**Consequences:**
- `FcNewItemIndicator` remains a confirmed component.
- Automatic row marking uses only an immutable Command Target Identity captured before dispatch from `[CommandTarget]` with a typed `ICommandTargetIdentityProvider<TCommand>` or a declared `SameAsSource` snapshot. Terminal `Material`, `NoOp`, or `Unknown` classification is independent; unknown identity or materiality suppresses publication.
- **[NON-GOAL for v1.0]** Commands whose target key is allocated server-side cannot declare a pre-dispatch target and therefore produce no fresh-row marker; a typed post-dispatch identity proof is tracked as DW-679. Operators see no indicator for those rows rather than a wrong one.
- Exactly one terminal producer boundary publishes indicators; indicator state is observable by generated grids and scope-safe per tenant and user; publication is atomic first-wins per `ViewKey`/`EntityKey` across distinct message IDs.
- A newly material fresh-row indicator is announced at most once per tenant/user/entity transition; expiry is silent. Forced-colors and reduced-motion modes preserve its meaning without relying on color or animation.
- Target-resolution outcomes are observable as EventId 5912 (`CommandFormTargetResolutionFailed`, category only) and 5913 (`CommandFormTargetResolutionSucceeded`, payload-free); the suppression rate `5912 / (5912 + 5913)` is the operator-facing health signal.
- Contracts: `_bmad-output/contracts/fc-nip-row-identity-producer-contract-2026-07-04.md` (base) and `_bmad-output/contracts/fc-nip-command-target-identity-contract-2026-08-12.md` (successor). Composed/live acceptance evidence: `_bmad-output/initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/legacy-evidence/tests/9-8-live-acceptance.md`.

### 5.4 Command Authoring, Lifecycle, And Safety

**Description:** Operators submit generated command forms and receive lifecycle feedback that distinguishes transport acceptance from projection-confirmed results.

#### FR-14: Submit commands through generated forms

Generated command forms must validate input, parse supported field types, dispatch commands, and preserve form state on retryable pre-accept failures (transport timeout, connection reset, HTTP 5xx before acknowledgement).

**Consequences:**
- Unsupported field types render placeholders rather than breaking the form.
- Nullable numeric fields compile and round-trip culture-aware formatting.
- Each operation uses a ULID `MessageId`. Before acknowledgement the Shell makes zero automatic retries. The optional post-acceptance correlation recovery uses the original `MessageId` and payload under FR-15.
- Client validation associates each error with its Fluent input, exposes a summary linked to invalid controls, focuses the summary after failed submit, preserves useful input, and supports keyboard navigation to the first invalid field.
- Asynchronous server rejection remains a lifecycle outcome and is not recast as field validation unless a support-safe field mapping exists.

#### FR-15: Surface command lifecycle states

The Shell must surface Submitting, Acknowledged, Syncing, Confirmed, Rejected, IdempotentConfirmed, NeedsReview, Warning, non-terminal Degraded, and terminal DegradedExhausted states.

**Consequences:**
- Accepted HTTP transport is not displayed as projection-confirmed success.
- Polling binds to the confirmed EventStore status endpoint.
- The mounted lifecycle measures elapsed time from acknowledgement. An operation that remains unconfirmed before its local deadline reaches non-terminal `Degraded` at the configured `TimeoutActionThresholdMs` (default 10,000 ms) and announces AM-17 once. At `MaxPendingCommandPollingDurationMs` (default 120,000 ms), it closes the unconfirmed operation as `DegradedExhausted` and announces AM-24 immediately, once. Later results cannot change the closed local lifecycle.
- Enabled status requests use the configured interval (default 1,000 ms) until the operation settles or reaches the local deadline. Setting either `PendingCommandPollingIntervalMs` or `MaxPendingCommandPollingPerTick` to zero independently disables requests. The acknowledgement-based deadline still applies and the pending summary describes the unconfirmed status accurately.
- An accepted response with unreadable correlation may trigger at most one recovery request using the original `MessageId` and payload after `CommandDispatchRetryDelayMs` (default 250 ms), within the remaining recovery budget. `CommandDispatchRetryAttempts=0` disables recovery. A skipped or unsuccessful recovery preserves Accepted with the original ID and unknown correlation. Verify timing and request counts with focused `FakeTimeProvider` cases. [UX-DR4](../ux-frontcomposer/ux-frontcomposer.md#ux-dr4---reusable-interaction-components) · [UX-SS-1](../ux-frontcomposer/ux-frontcomposer.md#ux-ss-1---state-by-surface-acceptance-matrix)
- Each state has defined entry evidence, user-visible meaning, permitted actions, recovery/timeout, announcement, and terminal/non-terminal classification. Progress uses a polite status channel; submit-blocking validation or rejection uses the focused error-summary/alert path. Each meaningful terminal transition is announced once and intermediate progress is coalesced.

#### FR-16: Enforce command safety

Command execution must respect authorization, destructive confirmation, form-abandonment guard, and FC-CNC one-at-a-time execution.

**Consequences:**
- `[RequiresPolicy]` is evaluated before `BeforeSubmit` and again afterward for protected commands.
- The service boundary also enforces authorization through `AuthorizingCommandServiceDecorator`.
- FC-CNC v1 blocks later local submits rather than queueing or batching them, preserves the in-flight command, and presents localized, accessible feedback that a later submit was not queued.
- A blocked second submit keeps focus usable, announces the reason once, and leaves the in-flight command as the only operation whose lifecycle may advance.
- The form-abandonment guard activates after `FormAbandonmentThresholdSeconds=30` of edits.

### 5.5 MCP Agent Surface

**Host retirement.** FrontComposer maintains `Hexalith.FrontComposer.Mcp` for existing consumers. Retirement requires owner approval of each capability’s replacement or withdrawal, including command, resource, skill, admission, and lifecycle behavior. Resource and lifecycle replacements require approved generic McpCli contracts. Account for every host consumer and move the FK01–FK04 consumers first. Retire the host and `Hexalith.Projects.Mcp` together only after K12 Web/Chatbot UI evidence, Projects 6.7 cutover, DW-82 publication, and selected-environment live, release, and rollback acceptance. FR-17 through FR-19a apply until that joint cutover. The local compiler CLI retains its independent support contract in §5.6. [Retirement dependencies and inventory](../../../README.md#legacy-compatibility-surfaces)

**Current compatibility behavior.** The MCP server exposes generated commands and projections to agents using the same domain descriptors while enforcing fail-closed security and schema compatibility.

#### FR-17: Expose generated command tools

In the legacy FrontComposer MCP host, each visible generated command appears as a tool with descriptor-derived JSON schema and bounded acknowledgement output. The `Hexalith.McpCli` replacement uses its generic tool set and must preserve approved command schema and acknowledgement semantics before this host retires.

**Consequences:**
- Tools are built dynamically at each `tools/list` and named `{BoundedContext}.{CommandType}.Execute` (namespace-qualified when ambiguous).
- Server-controlled fields (`TenantId`, `UserId`, `MessageId`, `CorrelationId`) cannot be accepted from tool input.
- Command invocation injects tenant/user/message/correlation fields server-side.

#### FR-18: Expose projection and skill resources

The legacy FrontComposer MCP surface exposes tenant-scoped projection resources and the embedded FrontComposer skill corpus. Adopted AD-23 withdraws K07 documentation and K08 synthetic lifecycle; eligible business-state reads require decorated Queries and owner evidence before the legacy host retires; McpCli v1 does not claim them.

**Consequences:**
- Projection resource URIs are `frontcomposer://{bounded-context}/projections/{projection-name}` and match generated descriptors exactly.
- Skill resources (`frontcomposer://skills/{id}`, manifest `frontcomposer://skills/manifest`) are framework-global reference material, are served only from validated `agent-reference` sections, and intentionally bypass `IFrontComposerMcpResourceVisibilityGate` because they carry no tenant data.
- Oversized skill resources fail closed (`response_too_large`) instead of truncating silently.

#### FR-19: Enforce MCP fail-closed admission and compatibility

The legacy MCP host must retain tenant tool and resource visibility gates, schema fingerprint negotiation, and opaque admission failures until retirement. The `Hexalith.McpCli` replacement must pass equivalent authorization and disclosure evidence for each approved capability. The compatibility guarantee is specified below. The guarantee is exact but limited. **For tools, hidden and absent are indistinguishable for the same caller. For resources, reads of registered-but-hidden resources are indistinguishable from unauthorized reads. The resource catalog itself is disclosed, and the SDK answers unregistered URIs.**

| Request class | Public shape | Guarantee |
| --- | --- | --- |
| `tools/list` handler with no agent context, missing tenant, or catalog failure | Successful `ListToolsResult` with an empty `Tools` collection; the mapped HTTP endpoint challenges an unauthenticated request before the handler | An authenticated caller always sees at least the lifecycle tool, so an empty handler list and the HTTP challenge disclose credential validity. Accepted 2026-09-26 in the exact-candidate MCP-APP-1 review. |
| `tools/call` for an unknown, hidden, unauthorized, tenant-less, or policy-denied tool (including the lifecycle tool) | Structured `category: "unknown_tool"` plus `docsCode: "HFC-MCP-UNKNOWN-TOOL"`, `suggestion`, the caller's own `visibleTools` (possibly `continuation: "visible-list-truncated"`); text `Request failed.` | Byte-identical for hidden and absent for the same caller. |
| `tools/call` for a visible tool with an incompatible client schema | Structured `category: "schema-mismatch"`; no side effect | Distinct from hidden by design (the tool is visible). |
| `resources/list` | The static generated descriptor catalog (URI, name, title, description of every projection and skill resource), identical for every caller | Not tenant-filtered and not gated. Discloses bounded-context and projection names. Accepted 2026-09-26 in the exact-candidate MCP-APP-1 review. |
| `resources/read` for a registered projection that is hidden, unauthorized, tenant-less, or policy-denied | Text token `unknown_resource`; hidden takes precedence over schema failures | Indistinguishable across those causes. |
| `resources/read` for an unregistered URI | ModelContextProtocol SDK default not-found error, not `unknown_resource` | Absent is distinguishable from hidden for resources; stated, not hidden. Wire-level test is part of G-7. |
| `resources/read` for a visible projection with an incompatible schema | Distinct schema category (for example `schema-mismatch`) | Distinct by design. |
| Skill resource read failure | `unknown_resource`, `malformed_request`, `canceled`, or `response_too_large` | Skills are global; no tenant guarantee applies. |

**Consequences:**
- Startup throws `InvalidOperationException` naming the missing `IFrontComposerMcpTenantToolGate` or `IFrontComposerMcpResourceVisibilityGate` registration.
- `MapFrontComposerMcp` attaches `RequireAuthorization()` to the mapped SDK endpoints. Hosts must configure authentication and authorization middleware and supply the policy and scheme; G-7 tests endpoint metadata and an unauthenticated HTTP request.
- `AllowAllMcpTenantToolGate` and `AllowAllResourceVisibilityGate` are sample/dev escape hatches only. `MapFrontComposerMcp` rejects either resolved gate outside Development before mapping an endpoint; custom gate behavior remains a host composition responsibility accepted in the exact-candidate MCP-APP-1 review.
- Schema negotiation kinds `Exact`, `CompatibleAdditive`, and `CompatibleWarning` allow side effects (D-14); `Incompatible`, `UnknownClientVersion`, `UnknownServerBaseline`, `HiddenOrUnknown`, `StaleDescriptor`, `UnsupportedAlgorithm`, `Unavailable`, and `SchemaIntegrityMismatch` block them.
- No public MCP response, log, or exception message echoes the requested tool name, fingerprint material, tenant identifiers, or internal exception text.
- Timing side channels (visible-vs-hidden evaluation cost) are out of scope for the readiness milestone; hidden and unknown tools share the coarse resolution path, and no timing bound is claimed.

#### FR-19a: Preserve command lifecycle across MCP requests

The lifecycle tool `frontcomposer.lifecycle.subscribe` is a polling read contract: an agent that invokes a command in one request must be able to observe its lifecycle in later requests and DI scopes.

**Consequences:**
- Lifecycle state lives in a singleton store with a scoped tracker; command-then-poll across scopes is covered by tests (Story 11.3, done).
- Hidden or unknown lifecycle lookups use the `unknown_tool` shape from FR-19.

### 5.6 CLI, Testing, And Adopter Tooling

FrontComposer owns the generator, UI, Testing package, and supported local `frontcomposer` compiler tool. The named exemption in AI.Tools plan 1.2.0 covers developer-initiated `inspect` and `migrate` only. Agent exposure, Gateway enrollment, and generated McpCli commands are outside this exemption. Host retirement in §5.5 leaves this local tool supported. [Named exemptions](../../../references/Hexalith.AI.Tools/hexalith-mcpcli-migration-instructions.md#named-local-tooling-exemptions-120-amendment)

#### FR-20: Provide `frontcomposer inspect`

The installed local tool must inspect the selected project’s generated output and diagnostics sidecars. It reports forms, grids, registrations, MCP manifest files, warnings, and errors. Building requires an explicit `--build` choice. Inspection without a build reports the files present on disk, which may predate source changes.

**Consequences:**
- Output supports text and JSON using `frontcomposer.cli.inspect.v1`.
- Severity filtering and fail flags have deterministic ordering.
- Generated-file paths default to project-relative output. Only an explicit `--absolute-paths` opts those paths into absolute output. Project and diagnostic sidecar paths retain their relative or redacted form.
- In the built Counter sample, the packaged tool reports a command form for `Counter.Domain.BatchIncrementCommand` and a projection grid for `Counter.Domain.CounterProjection`. Repeated inspection of the same output produces identical JSON. Both the Roslyn and legacy flat layouts are supported. A duplicate filename selects the compiler-emitted copy, and unrelated generators contribute no files. [Packaged regression](../../../tests/Hexalith.FrontComposer.Cli.Tests/ToolPackagingSmokeTests.cs) · [Layout regression](../../../tests/Hexalith.FrontComposer.Cli.Tests/InspectCommandTests.cs)

#### FR-21: Provide `frontcomposer migrate`

The supported local compiler CLI must plan and apply allowlisted Roslyn migrations across documented executable version edges.

**Consequences:**
- Dry-run is default.
- Immediately before replacing each eligible file atomically, apply revalidates its path and source hash. It refuses generated output, nested repositories, linked files or directories, and out-of-root targets.
- If the first of two files is replaced and writing the second fails, the first edit persists. A handled write failure exits with code 4 and reports `applied=false` in a completed `frontcomposer.cli.migrate.v1` report. Cancellation may leave earlier edits on disk and the report incomplete or absent. [Migration reference](../../../docs/reference/cli.md)

#### FR-22: Provide adopter testing support

The Testing package must provide a bUnit host, deterministic command/query/projection fakes, evidence capture, redaction, builders, and assertion helpers that cover realistic failure and policy states, not only happy paths.

**Consequences:**
- Public API drift updates `PublicAPI.Shipped.txt` intentionally.
- Evidence output is redacted by default.
- Adopter tests can simulate command success, rejection, timeout/stall, authorization denial, and paging/filter/sort (Story 11.6, done; formerly A1).
- The host and helpers can verify first-invalid navigation, summary-to-field links, input preservation, client-validation versus server-rejection behavior, state announcements and deduplication, blocked-submit feedback, route/tab/palette/dialog focus, keyboard-only recovery, and silent fresh-row expiry.

#### FR-23: Maintain component and skill documentation

FrontComposer must keep component docs, diagnostic docs, migration docs, and skill-corpus docs synchronized with the generated and runtime surfaces.

**Consequences:**
- Published docs under `docs/` pass the DocFX validation gate when changed.
- Skill-corpus docs satisfy required front matter and snippet/reference validation.
- The component documentation contract governs published page conformance and status obligations. Story 15.2 (DOC-A) verifies that pages appear in the index, the status map covers its four enumerated areas, and current component sources match the classified inventory and published contracts. The checks reject unclassified components. [Component documentation contract](../../contracts/fc-doc-component-documentation-2026-06-03.md) · [Component index](../../../docs/reference/components/index.md) · [Component documentation tests](../../../tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/FcDocComponentDocumentationContractTests.cs)
- The diagnostic registry is authoritative for diagnostic documentation and is checked by `DiagnosticRegistryTests`. [Diagnostic registry](../../../docs/diagnostics/diagnostic-registry.json)
- The CLI migration catalog defines executable migration edges. The migration index also lists explicitly classified manual-only package and API edges. Story 15.3 (DOC-B) checks the CLI guide link and verifies catalog, index, and published-guide parity in both directions, including executable and manual-only classifications. [CLI migration catalog](../../../src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs) · [Migration index](../../../docs/migrations/index.md) · [Migration CLI tests](../../../tests/Hexalith.FrontComposer.Cli.Tests/MigrationCommandTests.cs) · [Docs site validation tests](../../../tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs)
- The November 1 Epic 15 retrospective used prebuilt Release test assemblies at its `31fb36c0` inspection point and recorded 155 passing docs parity tests and 127 passing migration tests. OI-19 specifies the evidence needed for G-4. [Epic 15 verification](../tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/epic-maintainers-evolve-frontcomposer-without-contract-drift-retrospective.md#behavior-verification)
- Skill-corpus documentation is authoritative under `docs/skills/frontcomposer/**/*.md`, embedded by `src/Hexalith.FrontComposer.Mcp/Hexalith.FrontComposer.Mcp.csproj`, and checked by `tests/Hexalith.FrontComposer.Mcp.Tests/Skills/SkillCorpusTests.cs`. Cross-surface drift is enforced by `eng/validate-docs.ps1` and `docs/validation/producer-fingerprints.json`.
- These inventories are content-checked, not merely syntax-checked; documented FrontComposer identifiers and Fluent APIs must resolve against the selected catalog pin. `FcPageToolbar` is the public product contract; its internal Fluent composition is implementation-owned unless deliberately promoted to public API.
- Known stale public documentation is either corrected or listed as an owner-bound, time-bounded exception with a revisit condition.
- Generated/scratch planning docs remain outside `docs/`.
- The contingency page must match the catalog selected by the FrontComposer commit. On 2026-11-20 the page and catalog both name Components and Icons `5.1.0` GA. Story 15.4 delivered this documentation check (OI-10). Product and Architect acceptance of the selected identity remains open under OI-4. [Fluent contingency plan](../../../docs/fluent-ui-v5-contingency.md) · [November 20 Builds catalog](https://github.com/Hexalith/Hexalith.Builds/blob/dc55dcc2304a402ad297f939f4bf04f2834cf345/Props/Directory.Packages.props)

### 5.7 Package Release And Brownfield Remediation

**Description:** the readiness milestone depends on strict package, public API, release, and remediation quality.

#### FR-24: Publish only evidence-classified package artifacts

FrontComposer must publish only the expected NuGet package set (§11), using exact candidate bytes that were inventory-validated, consumer-validated, checksummed, manifest-bound, and classified as publishable before any NuGet or GitHub Release side effect.

**Consequences:**
- Conventional commits determine the version bump. Current execution truth is the legacy caller-owned publisher. `.github/workflows/release.yml` delegates to `.github/workflows/release-publish.yml`, whose protected `production` job runs the pinned Hexalith.Builds `prepare-domain-release` action and Semantic Release over the checked-out candidate. Its repository-variable gate and protected-production-environment approval are controls. They do not isolate candidate-controlled code from publication authority, so the path does not satisfy this requirement and is **not G-8 conformant**. Literal `false` is a deny-only stop; `true` never authorizes. The target contract is D-16/G-8; activation of the new workflow/action closure requires delayed policy activation, owner acceptance and implementation of the G-8 boundary.
- In the selected design FrontComposer’s read-only `release.yml` builder uploads one authenticated run-bound artifact. The separate `release-publish.yml` job in FrontComposer’s `production` environment consumes the packages as data and executes only authorized pinned code. It runs without a candidate checkout. The prior active policy binds both workflow blobs and the reachable actions. The publisher verifies the candidate, protected workflow signer, attestation or approved fallback, and final authorization before exchanging OIDC for its one-hour NuGet credential. Candidate code receives no publication secret, write scope, OIDC/attestation authority or signing material. [November 19 GOV-1 amendment](../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#frontcomposer-trusted-publishing-amendment--2026-11-19)
- Candidate GitHub assets are byte-identical to descriptor files. NuGet.org repository signing may add only the root `.signature.p7s`; verification requires a valid repository signature and byte-equivalent normalized ZIP members for every other entry. Any other addition, removal, or content drift is an incident; rebuilding or repacking is never equivalent evidence.
- The secretless builder runs inventory, exact-package tests, consumer validation, checksums, SBOM, symbols, and diagnostic early-denial checks against one prepared set, then uploads one authenticated `publication-candidate-<run_id>-<run_attempt>` artifact. Builder-side manifest/classification output is never a seal or authorization consumed by publication. The protected publisher independently validates the descriptor/policy/evaluator/file inventory, mints and verifies provenance attestation or the approved fallback, seals the final manifest, performs the final offline/live classification, and requires `publish_authorized=true` before side effects.
- The attempt classifier applies [AD-15](../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#ad-15--adopted-release-to-verifier-handoff-preserves-the-original-candidate) in its defined order, starting with the publication-start and possible external-effect conditions. A qualifying attempt that fails any compliant-candidate requirement is `partial-publish-incident` and requires immutable incident preservation, even when the external inspection finds zero bytes and a required archive is missing. If the higher-priority incident rule leaves the disposition undecided, evaluate the authenticated sole deferred sentinel and phase-required evidence in AD-15 order. `deferred-no-ci-handoff` is terminal, incident-bearing and permanent. Missing, duplicate, malformed or unauthenticated required handoff evidence resolves to `missing-artifact` under AD-15’s Priority 3 conditions.
- The `hexalith.release-evidence.v4` manifest uses byte-unique canonical representations and binds the exact authenticated candidate/GitHub asset bytes, the NuGet repository-signature and normalized-member equivalence rule, selected quality run, complete depth-1/2 `hexalith.dependency-graph.v1`, immutable dependency policy, authenticated run coordinates, and exact active-policy-authorized evaluator identities. Post-publication verification records the actual downloaded signed package and proves equivalence without rewriting the sealed authorization. A later default-branch helper cannot evaluate or relabel an earlier candidate; v1–v3 manifests are audit-only.
- Qualification/browser artifacts follow the §7 evidence policy: raw output is a CI workflow artifact or local scratch, and the owning story or spec records the commands, pass/fail counts, commit SHA and CI run link. It changes no release ledger disposition, authenticated publisher boundary or durable-release-evidence obligation.
- Durable evidence is attached to the GitHub Release; a 30-day Actions artifact is supplemental. The attempt-keyed ledger is append-only: reruns append observations and can never replace or weaken an incident. v4.1.1 still awaits owner hash/sign-off, and v4.2.0 through v6.3.0 (eighteen tags) still lack rows (G-1). v4.5.0 (2026-09-19) and v4.6.0 through v6.3.0 (including post-2026-11-19 legacy tags `v6.0.1`–`v6.3.0`; `PUBLISHED_BASELINE_VERSION = "6.2.0"`) were published after the 2026-09-09 halt adoption without a recorded exception or re-enable decision and need evidence-backed rows (NC-36; Story 17.14); historical blocked, invalid, or non-compliant releases remain permanently visible.
- REL-AI-1 is post-publication audit closure — the Release Owner confirms downloaded GitHub-asset hashes and the NuGet repository-signature/normalized-member equivalence result, then signs the ledger row — not a pre-publication control and not a pre-condition of any release. The circular reading in the 2026-08-12 text is withdrawn.
- The five identities remain distinct: the BUILD-REL-1 lineage anchor, execution pins by stage, the Builds catalog gitlink, the exact Builds actions revision for FrontComposer’s protected publisher, and the evidence-bound candidate. EXT-BUILDS-1 requires separate owner acceptance and AD-16 lineage admission of the action revision. G-2 requires that acceptance and authenticated provenance proof. G-8 requires publication-safety conformance. [Identity authorities, dated snapshots and caveats](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#2-dependency-governance-mechanism-moved-from-nfr-13--7--d-11)

#### FR-25: Preserve public contracts and deprecation paths

Public API baselines, schema contracts, CLI JSON schemas, generated-output paths, HFC diagnostics, and analyzer policy must evolve intentionally.

**Consequences:**
- Breaking public-surface changes update baselines, docs and migration plans. At FrontComposer `aa016201` the executable ApiCompat baseline and MSBuild default are `5.0.0`. Select any successor through the release-line compatibility policy and a reviewed evidence-backed change. Story 15.5 closed the earlier REL-BASE-1 task on 2026-11-01. [compatibility policy](../../../eng/release_compatibility.py) · [MSBuild baseline](../../../Directory.Build.targets) · [Story 15.5 closure](../archive-v6/build-records/spec-15-5-qualify-the-governance-transition.md#code-review-round-2--2026-11-01)
- New diagnostics use the documented HFC bands and XML docs.
- Schema canonicalization changes are treated as baseline-invalidating.
- `AnalysisMode=Recommended` with `TreatWarningsAsErrors=true` and built-in analyzers only is the repository baseline (Stories 11.20–11.23, done); exceptions are narrow, owner-bound entries in the policy ledger.

#### FR-26: Complete FC-NIP producer wiring

FrontComposer composes row-level fresh-item producer and consumer only through the approved and successor-amended FC-NIP contract.

**Consequences:**
- Fresh-row indicators are never inferred from SignalR nudges or unrelated projection refreshes.
- The base source is FrontComposer-owned pending-command row metadata; the successor requires explicit command-to-projection declaration, typed target-provider resolution or `SameAsSource`, pre-dispatch capture, and independent typed terminal materiality. EventStore status remains a lifecycle source keyed by `MessageId`, not a row identity source.
- Composition is complete: Stories 9.3–9.8 are done and the 9.8 live proof is the acceptance artifact. Residuals: DW-679 (server-allocated keys; the FR-13 non-goal) and the 9.8 deferred AppHost-fallback rebuild items are deferred work, not gates. DW-671–DW-678 and DW-680–DW-681 closed 2026-08-27.

#### FR-27: Retired/closed — tooling-governance follow-through

This stable ID is a completed Epic 10 traceability record and creates no implementation work. Its enduring outcomes are enforced by FR-20–FR-23, NFR-6, NFR-10, and D-15.

**Consequences:**
- Evidence reconciliation proves that CLI, diagnostics, migration, Testing, and documentation artifacts agree on current labels and outcomes.
- HFCM9002 production emission is **not approved**; it stays synthetic/manual sidecar evidence only (D-15).
- Testing redaction coverage proves evidence output does not leak support-sensitive data.

#### FR-28: Retired/closed — Epic 11 decision gates

This stable ID is a closed Epic 11 traceability record and creates no implementation work. Its enduring route and Contracts-boundary invariants are enforced by FR-2, FR-10, NFR-2, D-3, and D-5.

**Consequences:**
- Story 11.0 is the closed canonical generated-command-route decision record.
- Story 11.8 is the closed Contracts kernel split, compatibility, public API, and migration decision record.
- Completed Stories 11.7 and 11.11–11.14 retain their decision trace; neither decision record re-enters the queue.

#### FR-29: Remediate architecture-review release risks

Each defect class named by the 2026-07-04 architecture quality review must have an operator-visible or adopter-visible outcome, a fail-closed rule, and a verification artifact. Rows are the requirement; story IDs are references.

| Row | Outcome required | Review IDs | Story | State |
| --- | --- | --- | --- | --- |
| FR-29.1 Auth token lifecycle | Sign-out invalidates tokens; the token store evicts; no singleton captures scoped auth. | H2, M1 | 11.1 | Done |
| FR-29.2 Projection realtime resilience | Reconnect, terminal-close recovery with fallback enabled, and disconnection with fallback disabled follow FR-12 and NFR-8. | H6 | 11.2 | Done |
| FR-29.3 MCP cross-request lifecycle | FR-19a. | H4 | 11.3 | Done |
| FR-29.4 Return-path and storage-key safety | `ReturnPathValidator` and `StorageKeys` have direct tests; one key builder. | H7, H9 | 11.4 | Done |
| FR-29.5 Generated-code hygiene | One escaping implementation (`GeneratedLiteral`), one slug algorithm, linked stylesheets, nullable numerics compile. | H1, H3, H5, H8, H10 | PR #48, 11.0, 11.5, 11.7, 11.16 | Done |
| FR-29.6 Contracts boundary and enforcement | netstandard2.0-clean `Contracts`; `Contracts.UI` for Blazor/Fluent; no blanket NuGet-audit `NoWarn`; analyzer activation; exclusive logging ownership per site. | H11, H12, M-series | 11.8, 11.11–11.19, 11.20–11.23 | Done |
| FR-29.7 EventStore runtime identity | Verify the exact FrontComposer candidate, its EventStore and Builds gitlinks, the selected runtime/package identity and the passing CI evidence required by G-3. Store the capture and three migration decisions on the authorized same-repository record ref under the [November 16 record-storage decision](#approved-g-3-candidate-identity-and-record-storage--2026-11-16). | — | Story 16.1 capture, Story 16.3 disposition and Quality Gate 2c. Stories 11.24 and 11.25 retain their historical scope. | Open under G-3/D-12. The stopped preflight yielded no new qualification or migration approval. |

**Consequences:**
- Acceptance criteria for any new Epic 11 implementation story use Given/When/Then form before ready-for-dev.
- Post-11.18 logging hardening (for example `spec-low-logging-governance-hardening.md`, 2026-09-06) is NFR-10 follow-through, not a reopened FR-29 row.

#### FR-30: Enforce shell tenant scope

The Shell must scope every operator-facing read, subscription, count, and persisted preference to the resolved tenant and user, and fail closed when tenant context is missing.

**Consequences:**
- Projection queries resolve tenant through `IFrontComposerTenantContextAccessor`; a missing or stale tenant raises `TenantContextException` instead of querying.
- SignalR projection groups are keyed by `(projectionType, tenantId, scope)`; a stale tenant marks the group `Blocked`.
- Storage keys are `{tenant}:{user}:{feature}[:{discriminator}]`; persistence is skipped (HFC2105) when tenant or user is missing — there is no default tenant.
- Badge counts and home-directory counts read `0` and reconciliation is skipped without a tenant; `StorageReady` is not dispatched without tenant and user.
- The operator-visible result of missing tenant context is an explicit fail-closed state, never empty-looking data.

## 6. Cross-Cutting Non-Functional Requirements

- **NFR-1 Build strictness:** .NET 11 (SDK `11.0.100`, `rollForward: latestPatch`), `.slnx` only, nullable enabled, centralized package versions, `TreatWarningsAsErrors=true`, and `AnalysisMode=Recommended` with built-in analyzers only.
- **NFR-2 Dependency direction:** dependencies point down to Contracts; SourceTools references only Contracts; net11/Fluent-only code in multi-targeted projects is guarded.
- **NFR-3 Accessibility:** generated and hand-authored UI must conform to WCAG 2.2 AA and preserve accessible names, roles, keyboard operation, deterministic route/tab/palette/dialog focus, linked validation summaries, non-noisy live-region behavior, 320 CSS-pixel reflow/400% zoom, resilient text spacing, target size subject to the standard's exceptions, unobscured focus, reduced motion, and forced-colors meaning. Status and lifecycle meaning never depends on color, motion, or hover alone.
- **NFR-4 Fluent UI governance:** UI uses FrontComposer/Fluent UI Blazor v5 components and Fluent 2 tokens; raw interactive HTML controls and legacy tokens are forbidden except documented carve-outs.
- **NFR-5 Security:** MCP and Shell security fail closed within the exact guarantees of FR-19 and FR-30; server-controlled fields are never client-supplied; return paths, storage keys, tenant/user scope, auth state, and API keys have direct tests.
- **NFR-6 Privacy and support safety:** UI, logs, telemetry, MCP responses, evidence, and snapshots must not expose raw tokens, JWT payloads, raw EventStore metadata, stack traces, raw event payloads, or unrestricted PII.
- **NFR-7 Schema and evidence determinism:** canonical schema material, release-evidence values, fingerprint algorithms, baseline identity, and provenance validation are load-bearing public contracts. Every accepted evidence value has one byte-unique representation backed by cross-language hostile and golden vectors; independently built producers and verifiers cannot disagree on run identity, conclusion, or encoded bytes.
- **NFR-8 Reliability.** FR-15 governs the acknowledgement-based Degraded transition, independent local terminal deadline, configured polling cadence and optional accepted-correlation recovery. FR-12 governs projection recovery, including unbounded jittered retries capped at 30,000 ms, a 3,000 ms reconnected notice, a 10 s timeout per eligible terminal-close restart, and fallback polls at the configured interval (default 15 s) up to the configured lane cap. With fallback disabled, terminal close records `Disconnected` with zero fallback polls and zero automatic restarts. Command confirmation requires authoritative evidence.
- **NFR-9 Performance.** Palette scoring follows the `PaletteScorerBench` thresholds and generated rendering follows `RazorEmitterPerformanceTests`. Cache-backed hot paths respect configured `FcShellOptions` caps. Defaults and supported ranges are `MaxPendingCommandEntries` 100 (1–1,000), `MaxProjectionFallbackPollingLanes` 8 (1–100), `LocalStorageMaxEntries` 500 (50–10,000), and `MaxUnfilteredItems` 10,000 (100–1,000,000). Benchmark threshold changes require benchmark evidence and Release Owner approval.
- **NFR-10 Observability:** FrontComposer uses `FrontComposerActivitySource`, source-generated `LoggerMessage` sites bound after `IsEnabled`, and sanitized structured logs for operator-relevant failure paths (including EventIds 5912/5913), with tests or snapshots proving tokens, JWT payloads, raw EventStore metadata, raw event payloads, stack traces, and unrestricted PII are absent.
- **NFR-11 Testing:** the milestone's mandatory lanes are: solution-level default lane with `DiffEngine_Disabled=true`; Governance (`FluentConformanceTests`, `InfrastructureGovernanceTests`, drift tests, the G-7 audit, and G-8 release-governance checks); Contract; snapshot verification; PublicAPI baselines; ApiCompat against the published baseline; Pact consumer checks plus live-compatibility Pact provider evidence reconciled to the approved EventStore identity (D-12); property tests where configured; semantic DocFX/inventory validation; the Epic 9 live-proof lane; and e2e/bUnit accessibility evidence for state announcements, validation/rejection, focus, keyboard recovery, reflow/zoom, text spacing, target size, focus-not-obscured, forced colors, and reduced motion. Test projects run individually; the `.slnx` is for restore/build.
- **NFR-12 Release evidence:** only the protected candidate-free publisher may authenticate the publication candidate, mint/verify provenance attestation or the approved fallback, seal `hexalith.release-evidence.v4`, perform final offline/live classification, and require `publish_authorized=true`. The final manifest binds exact candidate asset checksums, inventory, consumer validation, symbols, SBOM, selected-run coordinates, evaluator identities, and attestation/fallback. Candidate GitHub assets remain byte-identical; NuGet downloads may add only a valid root `.signature.p7s`, with every other normalized ZIP member byte-equivalent. Candidate code is isolated from publication authority; every attempt receives a total disposition; append-only evidence cannot be weakened by reruns or later-branch code. Author signing and RFC 3161 timestamps are not requirements.
- **NFR-13 Dependency governance:** compatibility is established from versioned semantic shared-catalog profiles and affected-module standalone Release/NuGet restore/build evidence, never from historical commit or fingerprint allowlists. `hexalith.dependency-graph.v1` is exactly depth 1–2; collection never recursively initializes nested submodules and fails closed above the ratified ceilings recorded in the addendum and `eng/dependency-graph-policy.json`.

## 7. Constraints And Dependencies

- **Runtime and framework.** FrontComposer uses .NET 11, C# latest, Blazor, Fluxor, Roslyn, the ModelContextProtocol SDK, SignalR, OIDC and NUlid. The November 29 snapshot at FrontComposer `54ebcdf3` selects Builds `e66d782a769ac98afca6ee347171de2df1137198`, whose catalog pins Components and Icons `5.1.0` GA. D-13/OI-4 requires exact-version revalidation and a dated Product Owner and Architect decision. The [Story 13.9 decision](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-fluent-app-1-decide-the-exact-fluent-ui-v5-posture-plan.md#product-decision-receipt) declined the earlier `5.0.1` pair. For another candidate, read its gitlink with `git ls-tree <commit> references/Hexalith.Builds` and bind the Pact and Fluent evidence to that revision. The [identity register](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#2-dependency-governance-mechanism-moved-from-nfr-13--7--d-11) preserves prior selections.
- **Packable target frameworks:** `Contracts` and `Schema` multi-target `net11.0;netstandard2.0`; `SourceTools` is `netstandard2.0`; `Contracts.UI`, `Shell`, `Mcp`, `Testing`, and `Cli` are `net11.0`. Adopters moving from FrontComposer 5.x to 6.x must retarget their runtime applications to .NET 11. [SDK selection](../../../global.json) · [6.0 migration guide](../../../docs/migrations/5.0-to-6.0.md)
- **External systems:** Hexalith.EventStore for command/query/projection backend at the D-12 identity; Hexalith.Tenants as the obligated first adopter (G-6); other Hexalith domain modules as adopters.
- **Repository policy:** root-declared submodules under `references/` only; never recursive submodule initialization; never modify submodule files without explicit approval.
- **Dependency policy:** one closed, versioned FrontComposer-owned policy (`eng/dependency-graph-policy.json`) defines trusted repository identities/paths, semantic profiles, affected-module dispositions, evaluator authorizations, and limits; candidate policy changes cannot authorize themselves (mechanics in the addendum).
- **Published docs:** `docs/` is a CI-gated DocFX site and not scratch space.
- **Generated output:** generated files are not hand-edited; changes flow through SourceTools or Annotated Domain Types.

**Evidence storage (owner decision 2026-10-23; supersedes the 2026-10-21 storage amendment, Stories 15.6/15.7 and `../sprint-change-proposal-2026-10-21/sprint-change-proposal-2026-10-21.md`).** Proof is the repository's tests plus CI. A story or spec records the commands run, pass/fail counts, commit SHA and CI run link; no committed evidence packet, manifest, runtime-identity record, replay lane or external evidence store exists. Every `evidence/` folder is ignored local scratch, and raw output (reports, traces, screenshots, logs, binlogs) stays local or in CI workflow artifacts. `eng/check-committed-files.sh` is the single enforcement point: the Husky `pre-commit` and `pre-merge-commit` hooks run it with `--staged`, and the Quality workflow's `committed-files` job runs it over every tracked file. It rejects any path under an `evidence/` folder (any depth or case, even force-added) and any file over 1 MiB outside its allowlist (`_bmad-output/initiative-frontcomposer/deferred-work.md`). Source-owned baselines (Pact JSON, visual snapshots, Verify files) remain tracked, and release-pipeline assets are GitHub release attachments, not commits. Any requirement in this PRD that names a committed evidence record now means the owning story or spec plus its CI run. For G-3, the [November 16 record-storage decision](#approved-g-3-candidate-identity-and-record-storage--2026-11-16) specifies which ref holds that story/spec and its receipts.

**G-8 conformance evidence (November 21; owner-count protocol aligned November 29).** Retain the packet, raw check outputs and five reviewer reports with their sidecars in CI through the applicable protected approval PR(s) under the spine's owner-count protocol (one unchanged protected-main PR with the sole Release Owner's GitHub-verified approval commit when the active policy names one Release Owner, or the evidence PR and distinct approval-projection PR when it names two or more Release Owners), allowing time for review. The owning Story 17.10 spec records the candidate, policy, producing runs and attempts, artifact and member identities, hashes and the authenticated approval. Each required live PR check must retrieve and verify the originals. Expiry before a required verification calls for a complete fresh qualification and reviews. The merged record preserves the historical decision after expiry. Product release assets and incident preservation follow their existing FR-24 rules. [Approved course correction](../sprint-change-proposal-2026-11-21/sprint-change-proposal-2026-11-21.md) · [GOV-1 approval protocol](../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#deferred)

## 8. MVP And Milestone Scope

### 8.1 Existing Baseline In Scope

- Shell foundation, bootstrap validation, layout, accessibility, localization, docs, settings, theme, density.
- Read-only projection experience: navigation, home, palette, generated projection rendering, DataGrid states, filtering, detail, realtime update handling with recovery.
- Command authoring and lifecycle: generated forms, density, pending identity, polling, budgets, safety, authorization, destructive confirmation, abandonment guard, FC-CNC.
- Row-level fresh-item indicators through FC-NIP command target identity.
- MCP surface: generated command tools, projection resources, skill corpus, fail-closed gates, schema negotiation, cross-request lifecycle.
- Customization levels and override diagnostics.
- Supported local compiler CLI for inspection and migration, drift detection, Testing package with failure-state fakes, public API baselines.
- Aspire-grade visual refresh and Fluent governance policies.

### 8.2 Readiness Program Status

- **Epic 9:** done. Stories 9.1–9.8, E9-AI-1…E9-AI-6, the retrospective, and the 9.8 live proof are completed delivery history. G-5/E9-APP-1 and OI-1 closed on 2026-10-20 through Administrator's explicit acceptance in the [Story 13.8 Product decision](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md#product-decision-receipt), citing record revision `4e9b2423c228d0f940884389ecf0bd90f0d4264b` and candidate `7a5737630611b4d54b0180a3fa4c9c4ccd23a28c`. Historical delivery, exclusions, the default-lane restore blocker, and fallback residuals remain unchanged.
- **Epic 10:** done; tooling-governance and Testing-redaction outcomes remain reusable evidence.
- **Epic 11:** done for its bounded delivery. Stories 11.0–11.9 and 11.11–11.32 are completed history (there is no 11.10; it was split into 11.11–11.14). Story 11.25 delivered a technical identity capture only; it did not grant migration approval or close G-3. E11R-AI-1 remains open but is re-homed to EVT-ID-1/EVT-APP-1 so later tuple drift does not rewrite Story 11.25.
- **Epic 15 validator repair.** The September 22 readiness check found Story 11.32's File List missing or incomplete. Story 15.1 (PLAN-INT-2) closed the bounded repair on October 22 at `8d964189`. The November 1 retrospective recorded a pass in default mode and strict-mode failures on five Epic 15 story records due to unmapped or interleaved commits. E15R-AI-7 owns the follow-up on integration practices that caused attribution failures. The deferred-work ledger tracks queue-row coverage outside Epic 11 and File Lists on completed dispatch specs. E15R-AI-6 owns the stale PLAN-INT-2 and DOC-A/B/C aliases. [September 22 readiness finding](../sprint-change-proposal-2026-09-22/sprint-change-proposal-2026-09-22.md) · [Story 15.1 closure](../tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/tickets/story-i-plan-int-2-restore-current-artifact-integrity-validation-plan.md) · [Epic 15 verification](../tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/epic-maintainers-evolve-frontcomposer-without-contract-drift-retrospective.md#behavior-verification) · [Retrospective actions](../tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/epic-maintainers-evolve-frontcomposer-without-contract-drift-retrospective.md#action-items) · [Deferred queue coverage](../deferred-work.md#deferred-from-story-151-review-2026-10-21) · [Deferred File List coverage](../deferred-work.md#deferred-from-code-review-of-spec-15-1-restore-current-artifact-integrity-validationmd-2026-10-22)
- **Release governance:** REL-1…REL-5 remain delivery history; REL-AI-1 is open (G-1). The 2026-09-09 GOV-1 gate failed publication-boundary architecture and implementation conformance. The graph/catalog core and November 16 source reconciliation are complete. The November 19 amendment selects the FrontComposer-owned publisher. G-2 evidence and acceptance, G-8 implementation and proof, and owner decisions remain open.

### 8.3 Out Of Scope For The Milestone

- Building rich `<AuditTimeline>` or `<ConsequencePreview>` components; the approved fallbacks (inline lifecycle status via `FcLifecycleWrapper` and the destructive-confirmation dialog) stand per readiness-request item AR10 (`../archive-v6/epics.md`).
- Fresh-row markers for commands with server-allocated target keys (FR-13 non-goal; DW-679).
- Replacing EventStore as the backend integration model.
- Non-Blazor/mobile/native shell surfaces.
- General-purpose no-code CRUD builder behavior.
- Hand-authored domain-specific page bodies for Tenants, Parties, or EventStore Admin beyond what the FrontComposer framework must support.
- Recursive or nested submodule management.
- Author-signed or RFC 3161-timestamped packages (deliberately dropped, REL-5).
- Publishing FrontComposer-owned container images.
- MCP timing-side-channel bounds (FR-19).

## 9. Success Metrics

Each metric names its evidence and its state. "Tests exist" or "workflow green" is never sufficient on its own (SM-C4). SM numbering is frozen (§3); SM-5 and SM-6 are secondary by design.

**Primary**

- **SM-1: Adopter bootstrap success** — Hexalith.Tenants, or Parties after a dated D-7 fallback decision, boots through the documented three-call path and renders at least one generated projection and one generated command using generated registration, projection and command form artifacts. The proof uses the adopter’s annotated types, normal EventStore client registrations and the documented shell bootstrap. It requires zero handwritten equivalents for the generated projection and form shown in the proof, and zero replacement registrations for the generated domain. **Evidence:** `references/Hexalith.Tenants/_bmad-output/implementation-artifacts/tests/tenants-bootstrap-acceptance.md`, `references/Hexalith.Tenants/_bmad-output/implementation-artifacts/tests/tenants-bootstrap-acceptance.json`, and Product decision `_bmad-output/initiative-frontcomposer/legacy-evidence/tests/tenants-g6-product-decision-2026-09-26.md`. **State: met 2026-09-26 for the exact 2026-09-25 Tenants run on candidate `05d122005d328ec8f15ecd276058be29730288c2`.** This is render and registration proof; no command outcome or EventStore exchange is claimed. Validates FR-1, FR-2, FR-7, FR-8. [Tenants render and registration evidence accepted by Product](../legacy-evidence/tests/tenants-g6-product-decision-2026-09-26.md)
- **SM-2: Release ledger integrity** — every publication-capable attempt has one immutable attempt identity and append-only disposition covering success, block, failure, cancellation, deferral, no releasable artifact, and partial publication. Verify FR-24’s AD-15 precedence with the publication-start case that has zero external bytes and a missing archive, the valid sole deferred sentinel and the applicable missing-artifact cases. Compliant publications additionally retain publisher-sealed `publish_authorized=true`, exact candidate/GitHub asset hashes, valid NuGet repository signatures with byte-equivalent non-signature normalized ZIP members, inventory/consumer/SBOM evidence, and Release Owner sign-off; incidents are never relabelled green. **Evidence:** `_bmad-output/implementation-artifacts/rel-ai-1-release-evidence-ledger.md` plus the accepted G-8 classifier/schema. **State: unmet** — v4.1.1 awaits sign-off; the eighteen known tags from v4.2.0 through v6.3.0 lack rows; the state model is open (G-1/G-8). Validates FR-24, FR-25, NFR-12.
- **SM-2a: Dependency provenance and release trust** — every publish-capable release seals and live-verifies the complete depth-1/2 graph, immutable active policy, authenticated selected CI/quality/Release/verifier coordinates, exact authorized evaluator closure, and split builder/publisher boundary; compatible pointer advances pass semantic-profile and affected-module gates without allowlist edits. **Evidence:** `eng/dependency-graph-policy.json`, authenticated run IDs, owner-accepted Builds actions revision, authenticated FrontComposer caller and protected publisher workflow identities, and passing GOV-1 revalidation. **State: graph/catalog core met; release trust chain and implementation conformance unmet** (G-2/G-8). Validates FR-24, NFR-7, NFR-12, NFR-13.
- **SM-3: Contract drift visibility** — intentional generator or schema changes update baselines, diagnostics, migration/deprecation artifacts, or release notes; accidental drift is caught by HFC1065/HFC1066, snapshots, PublicAPI, or ApiCompat before release. **Evidence:** `tests/Hexalith.FrontComposer.SourceTools.Tests/Drift/`, `eng/release_compatibility.py` lane. **State: met on the documented lanes. OI-11 records the completed baseline reconciliation.** Validates FR-6, FR-20, FR-21, FR-25.
- **SM-4: MCP leak/oracle audit** — an independent suite proves, for every request class in FR-19, exactly the guarantee stated there: byte-identical hidden-vs-absent tool shapes per caller; no list-vs-call or skill-vs-projection oracle beyond the disclosed catalog; an unregistered URI through SDK dispatch behaves as stated; failure responses and logs do not echo hidden requested tool names, fingerprints, tenant identifiers, or internal exception text (visible tool names intentionally appear in `tools/list` and caller-visible suggestions); `AllowAll*` gates absent from non-Development hosts; endpoint authentication present. **Evidence:** `McpSecurityGovernanceTests` together with `ToolAdmissionTests`, `McpCommandToolAdapterTests`, `ProjectionReaderTaxonomyTests`, `SchemaNegotiationPrecedenceMatrixTests`, and the candidate-bound G-7 packet. **State: met 2026-09-26 for the exact v2 candidate and independent MCP-APP-1 signoff.** Validates FR-17, FR-18, FR-19, FR-19a.
- **SM-7: Operator freshness trust** — the composed/live Epic 9 lane proves that a fresh-row indicator appears for rows the operator's own command materially changed, is never produced by a nudge, and clears per tenant/user; suppression rate `5912/(5912+5913)` is observable. **Evidence:** `_bmad-output/initiative-frontcomposer/tickets/epic-fresh-row-producer-and-row-identity/legacy-evidence/tests/9-8-live-acceptance.md` (candidate `7a573763`, 2026-08-27). **State: runtime behavior met, excluding server-allocated-key commands; announcement/forced-colors evidence is tracked by SM-6.** Validates FR-13, FR-26.
- **SM-8 Projection recovery.** With a positive polling interval, force a SignalR disconnect. Observe `Reconnecting` and verify the first fallback poll within one configured interval if the hub remains unavailable. Force a terminal close with an active subscription and verify fallback status while polling, automatic restart and rejoin, and resumed live updates with a reconnected notice when the hub returns. With `ProjectionFallbackPollingIntervalSeconds = 0`, force a terminal close and verify `Disconnected`, zero fallback polls, and zero automatic restart attempts. **State.** Story 11.2 covers runtime recovery and the disabled case. SM-6/OI-16 track truthful terminal-disconnection text and announcement evidence in UX-SS-1. Validates FR-12 and NFR-8. [Story 11.2](../tickets/epic-release-readiness-remediation-program/tickets/story-projection-realtime-resilience-plan.md) · [Subscription tests](../../../tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/ProjectionSubscriptionServiceTests.cs) · [Polling driver tests](../../../tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/ProjectionConnection/ProjectionFallbackPollingDriverTests.cs)
- **SM-9: Architecture-review closure** — every H1–H12 row in FR-29 has a done story and regression check, the EventStore identity is reconciled, and the publication-safety trust boundary passes GOV-1 revalidation. **Evidence:** FR-29 table; `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`; G-3 and G-8 artifacts. **State: H1–H12 closed; G-3 and G-8 open.** Validates FR-24, FR-29.
- **SM-10 Command outcome trust.** Confirmed requires authoritative command status or projection evidence. Under the default profile, assert non-terminal Degraded at 10,000 ms and the immediate, single terminal notice at the 120,000 ms local deadline. Exercise both polling-off settings independently with zero status requests, truthful pending text and the same acknowledgement-based deadline. Verify that later results leave the closed lifecycle intact, and exercise the enabled, disabled and unsuccessful correlation recovery paths under FR-15. One-at-a-time execution blocks a second submit with accessible feedback. **State.** Delivered lifecycle baseline. Candidate verification of the full acceptance cases remains under SM-6/OI-16. **Evidence.** Shell.Tests fake-time lifecycle and FC-CNC suites, with the candidate-bound polling-off summary and announcement evidence tracked under SM-6/OI-16. Validates FR-14–FR-16. [UX-SS-1](../ux-frontcomposer/ux-frontcomposer.md#ux-ss-1---state-by-surface-acceptance-matrix)

**Secondary**

- **SM-5: Testing harness usefulness** — adopter tests simulate command success, rejection, timeout/stall, authorization denial, paging/filter/sort, and redacted evidence using the Testing package. **Evidence:** `_bmad-output/initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-testing-harness-failure-modes-plan.md`; `src/Hexalith.FrontComposer.Testing/PublicAPI.Shipped.txt`. **State: core failure-state harness met; UX assertion expansion is OI-16.** Validates FR-22.
- **SM-6: UX governance stability** — the Governance and e2e/bUnit lanes report zero raw interactive-control, legacy-token, unlinked/dead CSS, unresolved public-component-name, journey-coverage, or accessibility-critical findings; state announcements including terminal projection disconnection, linked validation/rejection, route/tab/palette/dialog focus, keyboard recovery, 320 CSS-pixel reflow/400% zoom, text spacing, target size, focus-not-obscured, forced colors, and reduced motion all have deterministic evidence. **Evidence:** `FluentConformanceTests`, `InfrastructureGovernanceTests`, UX validation, and e2e/bUnit accessibility/visual lanes. **State: unmet for the added 2026-09-09 contract; OI-16.** Validates FR-8, FR-10–FR-16, FR-22, FR-23, NFR-3, NFR-4.

**Counter-metrics**

- **SM-C2: Visual polish cannot outrank contract safety.** UI refinement must not bypass accessibility, public API, or package-consumer constraints.
- **SM-C4: A green workflow, protected-environment approval, or manifest classification alone is not release success.** None proves candidate code was isolated from publication authority. A successful evidence workflow with `classification=blocked` or `publish_authorized=false` counts as a failed release; lane greenness never substitutes for G-8, the classified manifest, append-only ledger, or leak/oracle audit.
- **SM-C5: Backfilled ledger rows without downloaded-byte verification do not close G-1.** A row that records a tag but not the verified published hashes and a disposition is bookkeeping, not evidence.
- SM-C1 and SM-C3 (generated-file count, CLI output volume) are retired; they guarded pressures the program never exhibited.

## 10. Risks And Mitigations

- **Risk: planning artifacts drift behind delivery.** This PRD was stale by four weeks on 2026-09-08, and `../archive-v6/epics.md` still carries a 2026-07-17 table. Mitigation: §8.2 is restated from `sprint-status.yaml` on every update; OI-6 syncs `../archive-v6/epics.md`; readiness reruns after each correction batch.
- **Risk: the milestone table is mistaken for a publication switch.** Mitigation: §0 distinguishes documentation from authorization, but it no longer calls the active legacy path conforming. A release counts as FR-24-compliant only after G-8; frontmatter carries `v1_readiness_milestone_reached`, not a publication flag.
- **Risk of candidate-controlled code receiving publication authority.** The checked-in workflow definition gives the legacy protected job access to candidate source. The selected D-16/G-8 design isolates the builder and restricts the candidate-free FrontComposer publisher to authorized workflow and action identities. The November 19 stop receipt satisfied NC-35 at those timestamps, but four subsequent legacy publications (`v6.0.1`–`v6.3.0`) occurred without a recorded exception or re-enable decision, so a fresh authenticated NC-35 literal-`false` readback is required before G-8 qualification while keeping the latest `Hexalith.Builds` revision. Closing NC-34 requires implementation and conformance evidence.
- **Risk: published tags outrun or rewrite the evidence ledger.** Eighteen known tags from v4.2.0 through v6.3.0 lack ledger rows (including post-halt legacy releases v4.5.0 through v6.3.0 under NC-36), and an underspecified backfill could relabel incidents. Mitigation: G-1 requires immutable attempt identities, downloaded-byte evidence, permanent dispositions, partial-side-effect inspection, and append-only rerun observations; SM-C5 forbids paper backfill.
- **Risk: later-branch evaluator code changes historical truth.** Mitigation: FR-24/NFR-12/G-8 bind evaluation to the exact active-policy-authorized closure and original authenticated candidate; post-release verification is read-only and cannot authorize retroactively.
- **Risk of incomplete incident containment or premature retry.** The approved runbook sets targets of 15 elapsed minutes from detection to acknowledgement and 60 to containment. The November 17 tabletop exercised the procedure. Missing immutable preservation blocks recovery or retry until independently verified. Operators must record external effects, credential handling and remediation before the Release Owner can consider re-enable. [November 29 runbook approval](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#revised-runbook-approval-and-verification-confirmation--2026-11-29)
- **Risk of reusing evidence from an earlier runtime.** A dependency seal or a passing run on an earlier FrontComposer commit does not qualify another candidate. G-3 requires the selected runtime identities, exact-candidate proof and three named decisions on the authorized record ref.
- **Risk: MCP "fail-closed" is read as an isolation guarantee.** Mitigation: FR-19 states the exact guarantee per request class including what is disclosed; G-7 audits it; OI-2 requires a security sign-off by someone other than the author.
- **Risk: Fluent evidence from different identities is mistaken for target approval.** **Updated 2026-10-21:** the GA trigger fired on 2026-09-30 and is consumed. Product Owner + Architect recorded **not approved** for the then-selected Components + Icons `5.0.1` GA target in the [Story 13.9 decision receipt](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-fluent-app-1-decide-the-exact-fluent-ui-v5-posture-plan.md#product-decision-receipt); D-13/OI-4 remain open for the currently selected 5.1.0 GA pair. Re-decision requires the receipt’s hosted Quality evidence, with supported names verified at the exact pin and conformance/accessibility/visual revalidation on identity changes.
- **Risk: gitlink identity is confused with shared-catalog compatibility.** Mitigation: semantic profiles plus affected-module proof (NFR-13); exact SHAs are provenance only; G-2 names one SHA per purpose.
- **Risk: UX requirements are present but not deterministic enough for independent implementation and testing.** Mitigation: FR-8 and FR-10–FR-16 now define focus, state, validation, and announcement outcomes; OI-16 repairs the UX authority/supplements and closes high findings; SM-6 carries measurable accessibility evidence.

## 11. API Contracts / Public Surface

**Package inventory** (`eng/release-package-inventory.json` is the executable authority):

| Package ID | Packable | TFM | Public API baseline | Breaking-change policy |
| --- | --- | --- | --- | --- |
| `Hexalith.FrontComposer.Contracts` | yes | `net11.0;netstandard2.0` | ApiCompat vs published baseline | Major bump + migration notes |
| `Hexalith.FrontComposer.Contracts.UI` | yes | `net11.0` | `PublicAPI.Shipped.txt` (baseline override) | Major bump + migration notes |
| `Hexalith.FrontComposer.Schema` | yes | `net11.0;netstandard2.0` | ApiCompat | Canonicalization changes invalidate baselines (NFR-7) |
| `Hexalith.FrontComposer.SourceTools` | yes | `netstandard2.0` | ApiCompat; generated-output snapshots | Diagnostic/emit changes need snapshot + docs update |
| `Hexalith.FrontComposer.Shell` | yes | `net11.0` | ApiCompat; `PublicAPI.FcTbl.Shipped.txt` for the table contract | Major bump + migration notes |
| `Hexalith.FrontComposer.Mcp` | yes, migration compatibility only | `net11.0` | ApiCompat | Joint retirement with the Projects plug-in after all consumer, cutover, and evidence conditions in §5.5 |
| `Hexalith.FrontComposer.Testing` | yes | `net11.0` | `PublicAPI.Shipped.txt` | Major bump + migration notes |
| `Hexalith.FrontComposer.Cli` | yes (supported local compiler tool) | `net11.0` | JSON schemas below; excluded from library ApiCompat | Retain locally under AI.Tools plan 1.2.0 and maintain FR-20/FR-21 |
| `Hexalith.FrontComposer.UI` | no | `net11.0` | — | Sample host; never published (A3) |
| `Hexalith.FrontComposer.AppHost` | no | `net11.0` | — | Aspire reference host; never published |

**Other public contracts:**

- Source-generator input attributes (including `[CommandTarget]`) and the Generated Output path `obj/{Config}/{TFM}/generated/HexalithFrontComposer/`. The path may change only with a major version and a `frontcomposer migrate` edge; the supported machine-readable surface is the inspect/migrate JSON, not the folder layout.
- HFC diagnostics: `docs/diagnostics/diagnostic-registry.json` is the executable authority for the allocated Contracts (`HFC0001–HFC0999`), SourceTools (`HFC1000–HFC1999`), Shell (`HFC2000–HFC2999`), EventStore (`HFC3000–HFC3999`), MCP (`HFC4000–HFC4999`), and Aspire (`HFC5000–HFC5999`) bands, including public `HFC4001` and registry-approved cross-package exceptions such as `HFC1601`; migration tooling uses the separately governed `HFCM9xxx` family.
- CLI JSON schemas `frontcomposer.cli.inspect.v1` and `frontcomposer.cli.migrate.v1`.
- MCP identifiers: tool name `{BoundedContext}.{CommandType}.Execute`, lifecycle tool `frontcomposer.lifecycle.subscribe`, resource URIs `frontcomposer://{bounded-context}/projections/{projection-name}` and `frontcomposer://skills/{id}`; opaque tokens and their exact guarantee per FR-19.
- Schema fingerprint algorithms `frontcomposer.schema.sha256.canonical-json.v1` and `frontcomposer.schema.sha256.v1.sourcetools-blob`.
- Release evidence manifest `hexalith.release-evidence.v4`, publication candidate `hexalith.publication-candidate.v1`, verification handoff `hexalith.release-verification-handoff.v3`, release ledger `frontcomposer.release-ledger-record.v2`, and dependency graph `hexalith.dependency-graph.v1`.
- `_bmad-output/project-docs/api-contracts.md` (2026-06-02) is superseded by `_bmad-output/contracts/*` and `../architecture-frontcomposer/architecture-frontcomposer.md`; it is provenance only. `LEGACY-FR-*` / `LEGACY-NFR-*` identifiers in `../archive-v6/epics.md` are provenance only and must keep their prefix in any new trace.

## 12. Decision And Gate Register

| ID | Decision or gate | Owner | Default / current state | Blocks |
| --- | --- | --- | --- | --- |
| D-1 | Canonical PRD path | Product Owner | Amended 2026-09-08: `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md` is the only source of record; `../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md` is its addendum; the 2026-07-05 run copy is archived and immutable. | No §0.1 gate. |
| D-2 | Architecture and UX discovery | Product Owner | Resolved: `../architecture-frontcomposer/architecture-frontcomposer.md` and `../ux-frontcomposer/ux-frontcomposer.md` are canonical planning sources and the overflow homes for mechanism and visual rules; `project-docs` is provenance. | No §0.1 gate. |
| D-3 | Generated command route family | Product + Architecture | Resolved 2026-07-05: `/commands/{BoundedContext}/{CommandTypeName}`; contract `_bmad-output/contracts/fc-route-generated-command-route-contract-2026-07-05.md`. | No §0.1 gate; regression evidence only. |
| D-4 | FC-NIP row identity payload source | Product + Architecture | Decision recorded 2026-08-12 (successor contract); composition delivered by Stories 9.3–9.8 with live proof 2026-08-27. Product accepted the historical proof on 2026-10-20 in the [Story 13.8 Product decision](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md#product-decision-receipt). Non-goal: server-allocated keys (DW-679). Residuals: all three Story 9.8 AppHost-fallback obligations remain open — complete candidate dependency rebuild, structured build invocations/results, and explicit serialized-log redaction policy. The accepted four lifecycle subscriber faults are separately tracked in [DW-1984](../deferred-work.md#dw-1984-investigate-the-four-lifecycle-subscriber-faults-in-the-accepted-story-98-proof). | G-5 closed 2026-10-20; no remaining D-4 approval gate. |
| D-5 | Contracts kernel split release posture | Architecture + PM | Resolved and delivered (Stories 11.8, 11.11–11.14). | No §0.1 gate; regression evidence only. |
| D-6 | FR-24 release model and ownership | Release Owner | Amended 2026-09-09 for the target release model; current execution reconciled 2026-11-16: unsigned candidates remain repository-signed by NuGet.org and the target evidence manifest is `hexalith.release-evidence.v4`, but `.github/workflows/release.yml` currently delegates to the legacy caller-owned `.github/workflows/release-publish.yml` and its `HEXALITH_RELEASE_PUBLISH_ENABLED` gate. That path is not G-8 conformant. Exact-SHA dispatch and protected-environment approval are controls, not proof of candidate/credential isolation. REL-AI-1 remains post-publication audit; the target publication boundary and halt posture are D-16/G-8. | G-1, G-8. |
| D-7 | Success metric targets and adopter fallback | Product Owner + Release Owner | Amended 2026-09-09: §9 states each metric's evidence and state. If Tenants cannot produce G-6 evidence, Product chooses Parties as substitute adopter or holds the milestone; Parties inherits the identical evidence obligation and a hold leaves G-6 open. The 2026-09-26 Tenants G-6 acceptance did not invoke this fallback, and Story 12.2 / ADOPT-APP-1 was closed as not required on 2026-09-27 (`_bmad-output/initiative-frontcomposer/tickets/epic-adopters-launch-an-operations-ready-domain-shell/tickets/story-a-adopt-app-1-conditional-select-a-substitute-adopter-plan.md`). Any future invocation needs a new dated Product decision and a new story. | G-6, now closed on Tenants proof. |
| D-8 | UX artifact shape and completeness | Product + UX | Amended 2026-09-09: the three-file authority chain is `_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md` (canonical), `_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-07-05/ux-design-detailed-2026-07-05.md` (visual supplement), and `_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-07-05/ux-experience-2026-07-05.md` (behavior/journey supplement). FC-IA-1 is supporting decision history. This shape is sufficient but not handoff-ready; OI-16 repairs the 2026-09-09 gaps before re-approval. | G-4 through OI-16. |
| D-9 | PRD status approval | Product Owner | Resolved 2026-07-05 for D-1…D-8. **Re-approval pending** for the exact current PRD and addendum SHA-256 pair. OI-10 documentation is complete. OI-4, OI-16, OI-19 and a refreshed digest-bound postfix reviewer gate still precede approval. Document approval never authorizes publication or the milestone. | G-4. |
| D-10 | Built-in analyzer target and activation | Architecture + Product + Release Owner | Resolved 2026-07-16 and **delivered**: `AnalysisMode=Recommended` active since Story 11.23 (2026-08-08). | No §0.1 gate. |
| D-11 | Shared-catalog compatibility and dependency provenance | Architecture + Product + Release Owner | Ratified 2026-07-19; reconciled 2026-09-22 and 2026-11-16. The owner-accepted BUILD-REL-1 lineage anchor/predecessor is `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a`. The November 19 amendment requires an owner-accepted Builds actions revision (EXT-BUILDS-1) for FrontComposer’s protected publisher. The exact acceptance and AD-16 activation remain outstanding. The execution pins and the Builds catalog gitlink are cited by their authorities in the [identity register](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#2-dependency-governance-mechanism-moved-from-nfr-13--7--d-11), with dated snapshots. On 2026-11-16 the Release pin was `360a2b9c4e96809365a7de785be9a68152d5ac28` and the gitlink `65fd22f37b9fad64b595841923cdbe050563ab99`. The 2026-09-22 values, pin `4eb33928a1d8c7775f97221cf9edc171db0cb5f8` and gitlink `2fba3497043fe5ffcfe4dc44c51a09eae9b950ab`, are historical. Prior evidence and candidate identities retain their exact provenance. The graph/catalog core remains implemented, but GOV-1 implementation conformance is open. `eng/dependency-graph-policy.json` is executable authority; GOV-SRC-1 owns future source drift and GOV-ACCEPT-2 requires a dated Product and Release Owner decision after reproducing the nine source digests at the reviewed commit. [Story 17.1 current source digests](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-after-the-2026-11-29-readiness-reconciliation) | G-2, G-8. |
| D-12 | EventStore runtime identity | EventStore maintainer + FrontComposer maintainer + Release Owner | The [November 16 record-storage decision](#approved-g-3-candidate-identity-and-record-storage--2026-11-16) governs EVT-ID-1 capture and EVT-APP-1 approval for each exact candidate. Keep main at tested T and store the owning records on a separately authorized ref. Story 11.24/v1 and 11.25/v2 are historical, v3 was withdrawn, and the green Quality run `43755163930` and engineering capture for `e0eef14d` apply only to C. The original EventStore authority was available for that attempt. OI-18 applies only if an ownership transfer becomes necessary. The [Story 16.3 stop disposition](../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#human-stop-disposition-and-accepted-next-action--2026-11-16) cancelled the slot for `ffb75718` and routed its preflight blocker to CiCd. The November 29 hosted recovery resolves that dependency prerequisite. G-3 records the remaining mutation and qualification work. [Story 16.3 hosted recovery and policy retirement](../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#hosted-recovery-acceptance-and-policy-retirement--2026-11-29) | G-3 open. |
| D-13 | Fluent UI Blazor v5 exact-identity posture | Product + Architecture | **Open.** The 2026-09-09 RC proposal was superseded by the [Story 13.9 decision receipt](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-fluent-app-1-decide-the-exact-fluent-ui-v5-posture-plan.md#product-decision-receipt): Components + Icons `5.0.1` GA **not approved**. The GA trigger fired on 2026-09-30 and is consumed. The receipt names verified APIs/tokens, mixed evidence identities, revalidation and re-decision requirements. After acceptance, a patch needs green Quality on the bump commit and a dated Architect addendum naming the exact version/run; a minor or major needs a new decision. A breaking Fluent update is a FrontComposer major with conformance and accessibility/visual evidence. At the November 29 snapshot both packages are pinned at 5.1.0 GA. [November 29 Builds catalog](https://github.com/Hexalith/Hexalith.Builds/blob/e66d782a769ac98afca6ee347171de2df1137198/Props/Directory.Packages.props) OI-4 requires a green hosted run and a new dated owner decision for that exact identity. | G-4 through OI-4 remains open. |
| D-14 | MCP schema side-effect classes, permissive gates, resource disclosure | Architecture + Security reviewer | New 2026-09-08: `Exact`, `CompatibleAdditive`, `CompatibleWarning` are approved side-effect-allowed classes; all other kinds block. `AllowAll*` gates are forbidden in non-Development hosts; the two shipped gate types are rejected at mapping. Custom gate semantics remain host-owned. The `resources/list` catalog disclosure, unregistered-URI SDK error, and `tools/list` credential signal were accepted for the exact v2 candidate by an independent reviewer on 2026-09-26 (OI-2). | G-7 (OI-3); OI-2 sign-off. |
| D-15 | HFCM9002 production emission | Product + Framework maintainer | Resolved 2026-07-05 (Story 10.4): production emission not approved; synthetic/manual sidecar evidence only. Contract: `_bmad-output/contracts/hfcm9002-production-emission-decision-2026-07-05.md`. | No §0.1 gate. |
| D-16 | Publication privilege boundary and incident posture | Architecture + Release Owner + Product Owner | Amended 2026-09-09: the GOV-1 spine has adopted AD-19's secretless builder and pinned candidate-free data-only publisher, and companion sources now project it. The interim posture halts production releases, names `HEXALITH_RELEASE_PUBLISH_ENABLED=false` as the deny-only emergency stop, and authorizes no current bounded risk exception. The November 17 tabletop exercised the 15/60-minute acknowledgement and containment targets. The November 29 digest-bound receipt approves the current runbook. The November 19 readbacks confirmed literal `false` at those timestamps, after which four additional legacy release tags (`v6.0.1`–`v6.3.0`) were published without a recorded exception or re-enable decision, so a fresh authenticated NC-35 literal-`false` readback is required before G-8 qualification while keeping the latest `Hexalith.Builds` revision. The selected protected job stays in FrontComposer and calls pinned Builds actions. Formal Product/Release acceptance, verified preservation, acceptance and AD-16 activation of the exact Builds actions revision, implementation conformance and re-enable remain separate obligations. [November 29 runbook approval](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#revised-runbook-approval-and-verification-confirmation--2026-11-29) | G-8. |

### 12.1 Question Disposition

**Closed:** D-1, D-2, D-3, D-5, D-10, D-15; FC-NIP composition (D-4 decision and delivery, plus Product acceptance on 2026-10-20 in the [Story 13.8 Product decision](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md#product-decision-receipt)); analyzer activation; author-signing requirement (dropped); rollback of the EventStore identity (rejected in D-12). D-8's artifact shape is retained, but completeness is reopened through OI-16.

**Routed with named owners:** the Hexalith.Builds `BUILD-REL-1` lineage anchor/predecessor was accepted 2026-08-08, while EXT-BUILDS-1 and FrontComposer acceptance remain routed through G-2/G-8. Current EventStore exact-tuple evidence and migration approval are routed through EVT-ID-1/EVT-APP-1 under G-3. Publication privilege and incident posture are routed through D-16/G-8.

**Awaiting confirmation (answer proposed, not decided):** OI-9 (A3 sample-host container), OI-12 (Product/Release acceptance of D-16 and its halt posture). **Updated 2026-10-21:** OI-4/D-13 is decided **not approved** for Components + Icons `5.0.1` GA in the [Story 13.9 decision receipt](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-fluent-app-1-decide-the-exact-fluent-ui-v5-posture-plan.md#product-decision-receipt) and remains open for revalidation and a new Product Owner + Architect decision on the currently selected 5.1.0 GA pair. The 2026-09-30 GA trigger is consumed.

**Accepted residuals:** DW-679 and the 9.8 AppHost-fallback deferred items; MCP timing side channels out of scope. The FR-19 credential signal, static catalog, SDK absent-resource distinction, and host composition limits were accepted for the exact v2 MCP candidate on 2026-09-26 (MCP-APP-1).

### 12.2 Open Items And Approved Work Mapping

The 2026-09-22 approved course correction classifies each item as implementable (I),
approval/evidence (A), or a non-sprint external dependency (X). Aliases are stable
handoff identifiers for the create-epics-and-stories workflow, not final story numbers.
No open item is closed merely because it has a target.

| ID | Class and target | Owner | Unblock condition | Gate | State |
| --- | --- | --- | --- | --- | --- |
| OI-1 | A — E9-APP-1 | Product Owner | Dated acceptance cites the Story 9.8 proof. Epic 9 delivery bookkeeping is already closed independently. | G-5 | Closed 2026-10-20 by Administrator, the requesting Product Owner; [Story 13.8 Product decision](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-e9-app-1-accept-the-completed-fresh-row-live-proof-plan.md#product-decision-receipt) accepts record revision `4e9b2423c228d0f940884389ecf0bd90f0d4264b` and candidate `7a5737630611b4d54b0180a3fa4c9c4ccd23a28c` with the preserved exclusions and residuals. |
| OI-2 | A — MCP-APP-1 | Independent security reviewer | Dated sign-off after MCP-SEC-1/2, covering every remaining FR-19 disclosure/oracle and host-authentication requirement. | G-7 | Closed 2026-09-26 for v2 candidate `942847d17eee54061bb9b7f7bde254b361abf802dbdb70ce21c460136c5aa00b`; signed disposition in the G-7 security-review packet. |
| OI-3 | I — MCP-SEC-1 and MCP-SEC-2 | Framework + Security QA | Non-Development allow-all use fails closed; endpoint authentication, SDK unregistered-URI behavior, isolation, redaction, leak/oracle checks, and a named SM-4 audit class pass. | G-7 | Closed 2026-09-26 for the v2 candidate: named audit 6/6, MCP suite 429/429, Governance lane 15/15. |
| OI-4 | A — FLUENT-APP-1 | Product Owner + Architect | One green hosted Quality run on a `main` commit selecting the exact identity, covering Chromium, Firefox, WebKit, accessibility-visual and Gate 3a bUnit, then a dated Product Owner + Architect re-decision citing its URL; human evidence remains under OI-16. | G-4 | **Open.** On 2026-10-21, Components + Icons `5.0.1` GA **not approved**; [Story 13.9 decision receipt](../tickets/epic-operators-trust-tenant-scoped-data-and-command-outcomes/tickets/story-a-fluent-app-1-decide-the-exact-fluent-ui-v5-posture-plan.md#product-decision-receipt). GA trigger fired 2026-09-30 and is consumed. DW-1985–DW-1987 own the bounded residuals; Story 13.9 completion records the 5.0.1 decision. A dated Product Owner + Architect decision on the currently selected 5.1.0 GA pair is outstanding. |
| OI-5 | I — ADOPT-KIT-1; X — EXT-ADOPTER-1; optional A — ADOPT-APP-1 | Product Owner + selected adopter maintainer | FrontComposer publishes the deterministic kit and the selected adopter publishes dated, candidate-bound three-call/projection/command proof. A Parties substitute requires D-7 approval. | G-6 | Closed 2026-09-26: Story 12.1 kit delivered; Tenants EXT-ADOPTER-1 evidence at `references/Hexalith.Tenants/_bmad-output/implementation-artifacts/tests/tenants-bootstrap-acceptance.md` and `references/Hexalith.Tenants/_bmad-output/implementation-artifacts/tests/tenants-bootstrap-acceptance.json` accepted in `_bmad-output/initiative-frontcomposer/legacy-evidence/tests/tenants-g6-product-decision-2026-09-26.md`. ADOPT-APP-1 was not invoked and was closed as not required on 2026-09-27. |
| OI-6 | I — PLAN-INT-1 | Product Owner + Architect | The five canonical artifacts agree on Epic 9/11 history, residual work, FR-30, and G/OI mappings. | — | Closed 2026-09-22 by this approved reconciliation |
| OI-7 | I — GOV-SRC-1 | Architect | PRD, architecture, FC-DEP-1, G2 request, GOV-1 source, current gitlinks, and provenance identities agree; drift reopens the item. | G-2, G-8 | GOV-SRC-1 delivered on November 16. Reproduce the current nine-source register at the reviewed commit for Story 17.12 and refresh it after edits. OI-13/GOV-ACCEPT-2 remains open for Product and Release Owner acceptance. [Story 17.1 current source digests](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-after-the-2026-11-29-readiness-reconciliation) |
| OI-8 | A — REL-LEDGER-1; I — REL-LEDGER-2 | Release Owner + Architect | Accept the state model and pending v4.1.1 owner hash/sign-off; append evidence-backed rows for the eighteen known tags from v4.2.0 through v6.3.0 and any subsequent applicable attempts without relabelling incidents. | G-1, G-8 | Open |
| OI-9 | A — REL-A3-APP-1 | Release Owner | Dated accept/revise/reject decision confirms the sample host is local/e2e only or updates §4/§11. | — | Open |
| OI-10 | I — DOC-C | Framework maintainer | The contingency page identifies the exact catalog-owned Fluent Components and Icons versions. | G-4 documentation prerequisite | Satisfied. Story 15.4 is done and both catalog entries and the page name 5.1.0 GA on 2026-11-20. E15R-AI-6 tracks the stale “proposed” DOC-C alias. OI-4 owns the separate Product Owner + Architect decision. [Story 15.4](../archive-v6/build-records/spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md) · [Fluent contingency plan](../../../docs/fluent-ui-v5-contingency.md) · [November 20 Builds catalog](https://github.com/Hexalith/Hexalith.Builds/blob/dc55dcc2304a402ad297f939f4bf04f2834cf345/Props/Directory.Packages.props) |
| OI-11 | I — REL-BASE-1 | Release Owner | Reconcile the published ApiCompat baseline under the release-line policy. | — | Story 15.5 and REL-BASE-1 closed by human decision on 2026-11-01 after the 4.7.0 → 4.7.1 → 4.7.2 history. The 2026-11-20 executable baseline is 5.0.0. The deferred policy-precursor owner acceptance and G-1 attempt-ledger backfill have separate owners and closure criteria. [Release evidence ledger](../../implementation-artifacts/rel-ai-1-release-evidence-ledger.md#story-155-code-review-round-2-and-closure--2026-11-01). [Story 15.5 closure](../archive-v6/build-records/spec-15-5-qualify-the-governance-transition.md#code-review-round-2--2026-11-01) · [compatibility policy](../../../eng/release_compatibility.py) |
| OI-12 | A — GOV-ACCEPT-1 | Product Owner + Release Owner + Architect | Dated acceptance cites AD-19, the caller, production halt, deny-only emergency stop, and no-exception posture. | G-8 | Open |
| OI-13 | A — GOV-ACCEPT-2 | Product Owner + Release Owner | Dated acceptance cites exact reconciled source digests and preserves all publication-safety invariants. | G-2, G-8 | Open |
| OI-14 | X — EXT-BUILDS-1; I — GOV-B through GOV-H | Framework + Builds maintainers | The exact Builds actions revision for FrontComposer’s protected publisher has owner acceptance and AD-16 lineage admission; all eight closure bundles have authenticated evidence; no unresolved Critical/High item remains; delayed activation selects the authorized FrontComposer workflow/action closure. | G-2, G-8 | Open |
| OI-15 | I/evidence — GOV-I | Release Owner + Security | `docs/release-incident-response.md` is approved and a dated tabletop exercises acknowledgement, containment, evidence preservation, credential handling, external-effect inventory, recovery and re-enable rules. | G-8 | GOV-I in review. The November 29 receipt binds the current runbook and verification. The November 17 tabletop is the rehearsal record for the response targets. Story 17.8 still requires independent verification of the immutable preservation capability before real recovery. [November 29 runbook approval](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#revised-runbook-approval-and-verification-confirmation--2026-11-29) |
| OI-16 | I — UX-A through UX-F | Product + UX + Framework + QA | Canonical state, focus, validation, lifecycle, fresh-row, responsive/accessibility, and testing-helper matrices have implementation and deterministic/manual evidence with no unresolved Critical/High finding. Include focused candidate evidence for narrow navigation, visible status labels and truthful polling-off command text from [Story 17.17](../archive-v6/epics.md#story-1717-i-fix-navigation-status-labels-and-pending-command-text). Framework implements the terminal-disconnection text and announcement defined in [UX-SS-1](../ux-frontcomposer/ux-frontcomposer.md#ux-ss-1---state-by-surface-acceptance-matrix) (SS-50/AM-32) under [Story 17.18](../archive-v6/epics.md#story-1718-i-show-terminal-projection-disconnection-truthfully). UX and QA verify that acceptance case on the candidate. Product records acceptance before G-4 closes. | G-4 | Open |
| OI-17 | A/evidence — GOV-J | Architect + Release Owner + Security | Deterministic checks and five review lenses pass on one unchanged authenticated candidate; every finding is dispositioned. | G-2, G-8 | Open |
| OI-18 | A — EVT-XFER-1, conditional | Product Owner + Architect + Release Owner | If invoked, a dated transfer names the receiving role, required evidence, trigger, and milestone effect before migration approval. The transfer itself does not close G-3. | G-3 | Not invoked for the recorded attempt (Story 16.2). Reopen only if ownership transfer is required. |
| OI-19 | Evidence — DOC-A and DOC-B | Framework maintainer + Documentation owner | Record passing parity results for the FrontComposer candidate submitted for G-4, identifying the source commit and test run. Cover the public component inventory, index, status, toolbar and tabs, plus migration catalog, index, executable/manual-only classifications and published guides. Identify any uncovered surface or unclassified guide and record the owners' disposition before closing OI-19. | G-4 | Open for candidate evidence and any remaining owner dispositions. Stories 15.2/DOC-A and 15.3/DOC-B are done. Their tracker aliases still say `proposed`, with reconciliation under E15R-AI-6. FR-23 cites the bounded retrospective evidence. [Sprint tracking](../archive-v6/sprint-status.yaml) · [Retrospective actions](../tickets/epic-maintainers-evolve-frontcomposer-without-contract-drift/epic-maintainers-evolve-frontcomposer-without-contract-drift-retrospective.md#action-items) |

The detailed independently completable story boundaries and dependency ordering are
approved in `../sprint-change-proposal-2026-09-22/sprint-change-proposal-2026-09-22.md` §7. Final numeric story identifiers
are allocated only by the create-epics-and-stories workflow.

## 13. Assumptions Index

- **A1 (retired):** the Testing harness must cover realistic failure and policy states. **Disposition:** delivered by Story 11.6; now FR-22 text.
- **A2 (retired):** readiness is judged by package-consumer safety and domain-module adoption. **Disposition:** promoted to §4 with Tenants named as the obligated adopter (G-6).
- **A3 (§4, §11):** the `Hexalith.FrontComposer.UI` sample host may be built as a local container image for e2e lanes only; no FrontComposer-owned image is published. **Disposition:** inferred from `eng/release-package-inventory.json` ("container image", not packable) versus the no-containers product statement; confirmation is OI-9.

## Approved G-3 / D-12 planning resolution — 2026-11-15

The Product Owner, Architect and Release Owner approved the qualification window, capture deadline, coordination and stop rules. The historical coordination attestation and deadlines applied to the November 15 attempt. [Approved scheduling and lineage amendment](../sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#planning-approval-receipt--2026-11-15)

### Review clarification of coordination, lineage and cadence — 2026-11-15

The approved clarification defines the stop triggers and hold-ending decision. It records the timing of the automation-owner attestation and the outstanding roster/acknowledgements for that historical attempt. [Review clarifications](../sprint-change-proposal-2026-11-15-epic-16-approval-lineage/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#review-clarifications--2026-11-15)

## Approved G-3 candidate identity and record storage — 2026-11-16

The Product Owner, Architect and Release Owner adopted Option A and §§3.1–3.5 prospectively. For each authorized candidate T, main, dispatch and checkout stay at tested T. The owning capture and all three migration receipts go on a separately authorized durable ref in the same repository. The Release Owner verifies their reachability and agreement with the exact project/configuration/TFM source or package selection, catalog version, gitlinks, same-attempt live results, overall Quality and independent push CI/Quality. Keep record commits off main until T is consumed. Apply the qualification window and stop rules in §0.1. [Approved record storage, timing and comparison rules](../sprint-change-proposal-2026-11-16/sprint-change-proposal-2026-11-16.md#planning-approval-receipt--2026-11-16)

The November 15 C/R/M record, stopped preflight for the November 17 slot and November 20 dependency seal are separate historical evidence. §0.1 records the November 29 recovery and the remaining G-3 qualification work. [Stopped preflight](../tickets/epic-maintainers-verify-and-approve-exact-runtime-compatibility/tickets/story-a-evt-app-1-approve-or-reject-the-exact-runtime-migration-plan.md#human-stop-disposition-and-accepted-next-action--2026-11-16) · [November 20 dependency seal](../../../eng/dependency-governance.md#2026-11-20-audit-correction)
