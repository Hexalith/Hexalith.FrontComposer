---
type: "epic"
title: "Release Readiness Remediation Program *(post-MVP quality hardening)*"
status: "done"
id: 11
parent: "initiative-frontcomposer"
covers: ["R7", "R10", "R12", "R19", "R20", "R23", "R24", "R26", "R29", "R30", "R32", "R33", "R34", "R35", "R36", "R37"]
sources: ["_bmad-output/initiative-frontcomposer/archive-v6/epics.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md"]
---

# Release Readiness Remediation Program *(post-MVP quality hardening)*

## Description

**Delivery status:** done. All implementable Stories 11.0–11.9 and 11.11–11.32 are completed
history. Story 11.25 is a completed technical capture, not migration approval; E11R-AI-1 remains
open under EVT-ID-1 (Story 16.1) and EVT-APP-1 (Story 16.3). Later tuple or validator drift creates new work and does not
rewrite this epic.

> **Source of record:** `../../sprint-change-proposal-2026-07-04/sprint-change-proposal-2026-07-04.md` (Correct Course, 2026-07-04), triggered by the
> full-repo architecture/engineering-quality review (`_bmad-output/project-docs/architecture-quality-review-2026-07-04.md`:
> no Critical, 12 High, ~28 Medium). A Minor-scope quick-win fix batch (UI-host `FcPageHeader` params, orphaned
> empty-state stylesheet, nullable-numeric codegen, `GeneratedLiteral` escaping incl. a latent quote-injection
> bug, nav-slug unification, theme-watcher disposal race, `@key` on reordering loops, hygiene) was applied
> directly under the proposal (PR #48); the stories below carry the Moderate/Major remainder. **Does not reopen
> completed Epics 1–10.** Epic 11 consumes completed Epic 10 governance evidence where a story cites it. Each story references the review finding IDs it closes in
> its Change Log (proposal success criterion), and the four blind-spot guard classes (unlinked stylesheets,
> dead scoped CSS, parameter-splat surfaces, cross-request lifetimes) each gain a durable Governance test.
> The workstream/current-state table below is authoritative. Do not infer an implementation candidate
> from file order, numeric sort, or a decomposition-parent heading. Stories 11.0 and 11.8 are completed
> decision records; Stories 11.11–11.14 are completed delivery records. Stories 11.17, 11.18, and
> 11.19 are nonimplementable decomposition parents. Only their materialized children carry queue state.
> Story 11.19d approved staged adoption of `AnalysisMode=Recommended` and materialized implementable
> Stories 11.20–11.23 as sequential, separately approval-gated phases; all are done. Story 11.24 is a
> completed historical EventStore authorization record. The approved 2026-09-12 retrospective-remediation
> extension added Stories 11.25–11.32; all eight are completed delivery history as of 2026-09-22.
>
> **Decision gates (contract-confirmation DoD, 2026-06-21 amendment - tracked, owned, dated):** **Story 11.0**
> (command/projection route contract) - owner **Architect + Product**, assigned **2026-07-05**, resolved
> **2026-07-05** with `/commands/{BoundedContext}/{CommandTypeName}` as the canonical generated command route
> family, recorded in `_bmad-output/contracts/fc-route-generated-command-route-contract-2026-07-05.md`.
> **Story 11.8** (Contracts kernel split
> decision and compatibility plan, amends the multi-TFM decision) - owner **Architect + PM**, assigned **2026-07-04**,
> resolved **2026-07-05** by approving the split and recording package-compat requirements in
> `_bmad-output/contracts/fc-contracts-kernel-split-compatibility-plan-2026-07-05.md`.
> **IA gate FC-IA-1** (module-tab route encoding + projection-flyout IA) was resolved and signed off
> on **2026-07-05** by **Product/UX + Architect**. Canonical module/tab routes are `/{module}/{tab}`;
> the projection flyout is secondary IA. The decision is recorded in
> `_bmad-output/contracts/fc-ia-1-module-tab-ia-decision-2026-07-05.md`.

### Epic 11 Workstreams And Current State

| Workstream | Stories | Current state on 2026-09-22 |
| --- | --- | --- |
| Completed delivery history | 11.0–11.9, 11.11–11.24 | Done; 11.24 and identity v1 remain historical authorization, not the current release target. |
| Identity capture and immediate gate recovery | 11.25–11.28 | Done. Story 11.25 captured technical identity history only; G-3 approval remains separate. |
| Runtime and evidence hardening | 11.29–11.31 | Done. |
| Artifact integrity | 11.32 | Done as accepted delivery history; current validator drift is proposed PLAN-INT-2. |
| Residual exact-tuple approval | EVT-ID-1, EVT-APP-1 | New work under G-3/E11R-AI-1, materialized as Stories 16.1 and 16.3; not part of completed Epic 11. |

Within logging remediation, ownership precedence is deterministic: 11.18a security/fail-closed sites
first, 11.18c command-lifecycle/projection/polling hot paths second, and 11.18b residual
Warning/Error/Critical sites last. A site belongs to exactly one child. Parent Stories 11.17, 11.18,
and 11.19 must never receive backlog or ready-for-dev status.

## Outcome

**Delivery status:** done. All implementable Stories 11.0–11.9 and 11.11–11.32 are completed
history. Story 11.25 is a completed technical capture, not migration approval; E11R-AI-1 remains
open under EVT-ID-1 (Story 16.1) and EVT-APP-1 (Story 16.3). Later tuple or validator drift creates new work and does not
rewrite this epic.

## Requirements

- R1 (parent R7, FR-7): Adopter apps can wire FrontComposer through `AddHexalithFrontComposerQuickstart()`, optional `AddHexalithDomain<TMarker>()`, and `AddHexalithEventStore(...)`.
- R2 (parent R10, FR-10): The Shell must generate navigation, home directory cards, command palette entries, projection routes, badges, and counts from Domain Manifest data.
- R3 (parent R12, FR-12): The Shell must query EventStore over HTTP, subscribe to projection changes over SignalR, and surface reconnect, disconnection, and reconciliation states.
- R4 (parent R19, FR-19): The legacy MCP host must retain tenant tool and resource visibility gates, schema fingerprint negotiation, and opaque admission failures until retirement. The `Hexalith.McpCli` replacement must pass equivalent authorization and disclosure evidence for each approved capability. The compatibility guarantee is specified below. The guarantee is exact but limited. **For tools, hidden and absent are indistinguishable for the same caller. For resources, reads of registered-but-hidden resources are indistinguishable from unauthorized reads. The resource catalog itself is disclosed, and the SDK answers unregistered URIs.**
- R5 (parent R20, FR-19a): The lifecycle tool `frontcomposer.lifecycle.subscribe` is a polling read contract: an agent that invokes a command in one request must be able to observe its lifecycle in later requests and DI scopes.
- R6 (parent R23, FR-22): The Testing package must provide a bUnit host, deterministic command/query/projection fakes, evidence capture, redaction, builders, and assertion helpers that cover realistic failure and policy states, not only happy paths.
- R7 (parent R24, FR-23): FrontComposer must keep component docs, diagnostic docs, migration docs, and skill-corpus docs synchronized with the generated and runtime surfaces.
- R8 (parent R26, FR-25): Public API baselines, schema contracts, CLI JSON schemas, generated-output paths, HFC diagnostics, and analyzer policy must evolve intentionally.
- R9 (parent R29, FR-28): This stable ID is a closed Epic 11 traceability record and creates no implementation work. Its enduring route and Contracts-boundary invariants are enforced by FR-2, FR-10, NFR-2, D-3, and D-5.
- R10 (parent R30, FR-29): Each defect class named by the 2026-07-04 architecture quality review must have an operator-visible or adopter-visible outcome, a fail-closed rule, and a verification artifact. Rows are the requirement; story IDs are references.
- R11 (parent R32, FR-29.1): Preserve authentication token lifecycle and scoped-lifetime safety.
- R12 (parent R33, FR-29.2): Preserve projection realtime resilience.
- R13 (parent R34, FR-29.3): Preserve MCP cross-request lifecycle behavior.
- R14 (parent R35, FR-29.4): Preserve return-path and storage-key safety.
- R15 (parent R36, FR-29.5): Preserve generated-code hygiene.
- R16 (parent R37, FR-29.6): Preserve Contracts boundaries and enforcement.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

The source-owned acceptance evidence covers the requirements attached to this epic; unresolved external prerequisites and approval gates are independently dispositioned.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Archived v6 breakdown](../../archive-v6/epics.md)
- [Epic retrospective](epic-release-readiness-remediation-program-retrospective.md)
