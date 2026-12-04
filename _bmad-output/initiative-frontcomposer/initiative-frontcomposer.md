---
type: "initiative"
title: "FrontComposer"
status: "in-progress"
sources: ["_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md", "_bmad-output/initiative-frontcomposer/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/spec-gov-1/spec-gov-1.md"]
---

# FrontComposer

## Description

This PRD is for Product, Architecture, UX, developer agents, and downstream BMAD story workflows preparing Hexalith.FrontComposer for the v1.0 readiness milestone. It consolidates the delivered product baseline, the completed post-MVP remediation program, and the remaining milestone gates into one product requirements source of record.

## Outcome

Build on the delivered FrontComposer runtime and preserve the source-of-record criteria for remaining product readiness, compatibility, security, and release decisions.

## Requirements

- R1 (FR-1): For each valid `[Projection]` type, the Source Generator must emit a projection view, Fluxor feature/actions/reducers, and registration artifacts.
- R2 (FR-2): For each valid `[Command]` type, the Source Generator must emit command form, lifecycle, renderer, registration, subscriber, bridge, and optional full-page route artifacts.
- R3 (FR-3): FrontComposer must support the documented vocabulary: projection roles, bounded contexts, badges, column priority, field groups, empty-state CTA, destructive confirmation, policy requirements, derived fields, icons, relative time, currency, display metadata, defaults, projection templates, and command target declarations.
- R4 (FR-4): Command form density is determined by non-derivable property count: `Inline` for 0-1, `CompactInline` for 2-4, and `FullPage` for 5 or more.
- R5 (FR-5): Adopters can override generated projection UI through Level-2 templates, Level-3 field slots, and Level-4 full-view overrides.
- R6 (FR-6): FrontComposer must bind producer and consumers through Schema Fingerprints and opt-in drift baselines.
- R7 (FR-7): Adopter apps can wire FrontComposer through `AddHexalithFrontComposerQuickstart()`, optional `AddHexalithDomain<TMarker>()`, and `AddHexalithEventStore(...)`.
- R8 (FR-8): The FrontComposer Shell must render a complete Blazor application frame with Fluent layout, skip links, providers, header, navigation, content, footer, and keyboard shortcuts.
- R9 (FR-9): The Shell must provide FC-LYT layout modes, shell-owned localized strings, and persisted theme/density preferences.
- R10 (FR-10): The Shell must generate navigation, home directory cards, command palette entries, projection routes, badges, and counts from Domain Manifest data.
- R11 (FR-11): Generated projection pages must provide filtering, empty/loading states, status indicators, expand-in-row details, column prioritization, slow-query notices, and max-items notices.
- R12 (FR-12): The Shell must query EventStore over HTTP, subscribe to projection changes over SignalR, and surface reconnect, disconnection, and reconciliation states.
- R13 (FR-13): The product must not infer row-level fresh indicators from projection nudges that lack row identity. FC-NIP owns the row identity payload and producer wiring.
- R14 (FR-14): Generated command forms must validate input, parse supported field types, dispatch commands, and preserve form state on retryable pre-accept failures (transport timeout, connection reset, HTTP 5xx before acknowledgement).
- R15 (FR-15): The Shell must surface Submitting, Acknowledged, Syncing, Confirmed, Rejected, IdempotentConfirmed, NeedsReview, Warning, non-terminal Degraded, and terminal DegradedExhausted states.
- R16 (FR-16): Command execution must respect authorization, destructive confirmation, form-abandonment guard, and FC-CNC one-at-a-time execution.
- R17 (FR-17): In the legacy FrontComposer MCP host, each visible generated command appears as a tool with descriptor-derived JSON schema and bounded acknowledgement output. The `Hexalith.McpCli` replacement uses its generic tool set and must preserve approved command schema and acknowledgement semantics before this host retires.
- R18 (FR-18): The legacy FrontComposer MCP surface exposes tenant-scoped projection resources and the embedded FrontComposer skill corpus. Adopted AD-23 withdraws K07 documentation and K08 synthetic lifecycle; eligible business-state reads require decorated Queries and owner evidence before the legacy host retires; McpCli v1 does not claim them.
- R19 (FR-19): The legacy MCP host must retain tenant tool and resource visibility gates, schema fingerprint negotiation, and opaque admission failures until retirement. The `Hexalith.McpCli` replacement must pass equivalent authorization and disclosure evidence for each approved capability. The compatibility guarantee is specified below. The guarantee is exact but limited. **For tools, hidden and absent are indistinguishable for the same caller. For resources, reads of registered-but-hidden resources are indistinguishable from unauthorized reads. The resource catalog itself is disclosed, and the SDK answers unregistered URIs.**
- R20 (FR-19a): The lifecycle tool `frontcomposer.lifecycle.subscribe` is a polling read contract: an agent that invokes a command in one request must be able to observe its lifecycle in later requests and DI scopes.
- R21 (FR-20): The installed local tool must inspect the selected project’s generated output and diagnostics sidecars. It reports forms, grids, registrations, MCP manifest files, warnings, and errors. Building requires an explicit `--build` choice. Inspection without a build reports the files present on disk, which may predate source changes.
- R22 (FR-21): The supported local compiler CLI must plan and apply allowlisted Roslyn migrations across documented executable version edges.
- R23 (FR-22): The Testing package must provide a bUnit host, deterministic command/query/projection fakes, evidence capture, redaction, builders, and assertion helpers that cover realistic failure and policy states, not only happy paths.
- R24 (FR-23): FrontComposer must keep component docs, diagnostic docs, migration docs, and skill-corpus docs synchronized with the generated and runtime surfaces.
- R25 (FR-24): FrontComposer must publish only the expected NuGet package set (§11), using exact candidate bytes that were inventory-validated, consumer-validated, checksummed, manifest-bound, and classified as publishable before any NuGet or GitHub Release side effect.
- R26 (FR-25): Public API baselines, schema contracts, CLI JSON schemas, generated-output paths, HFC diagnostics, and analyzer policy must evolve intentionally.
- R27 (FR-26): FrontComposer composes row-level fresh-item producer and consumer only through the approved and successor-amended FC-NIP contract.
- R28 (FR-27): This stable ID is a completed Epic 10 traceability record and creates no implementation work. Its enduring outcomes are enforced by FR-20–FR-23, NFR-6, NFR-10, and D-15.
- R29 (FR-28): This stable ID is a closed Epic 11 traceability record and creates no implementation work. Its enduring route and Contracts-boundary invariants are enforced by FR-2, FR-10, NFR-2, D-3, and D-5.
- R30 (FR-29): Each defect class named by the 2026-07-04 architecture quality review must have an operator-visible or adopter-visible outcome, a fail-closed rule, and a verification artifact. Rows are the requirement; story IDs are references.
- R31 (FR-30): The Shell must scope every operator-facing read, subscription, count, and persisted preference to the resolved tenant and user, and fail closed when tenant context is missing.
- R32 (FR-29.1): Preserve authentication token lifecycle and scoped-lifetime safety.
- R33 (FR-29.2): Preserve projection realtime resilience.
- R34 (FR-29.3): Preserve MCP cross-request lifecycle behavior.
- R35 (FR-29.4): Preserve return-path and storage-key safety.
- R36 (FR-29.5): Preserve generated-code hygiene.
- R37 (FR-29.6): Preserve Contracts boundaries and enforcement.
- R38 (FR-29.7): Reconcile and approve the exact EventStore runtime identity.

## Constraints

Use the governed repo, runtime and dependency rules in the canonical PRD §7. Do not replace immutable release evidence or change evidence-storage rules.

## Done when

- Required evidence and named approval conditions in the canonical PRD readiness milestone table are satisfied or explicitly dispositioned.
- Regression baselines, original decision receipts, and conditional work retain their separately scoped provenance.

## Boundaries

Migration creates no implementation, approval, release authorization or reopened delivery. Gates G-3, G-4 and G-8 remain subject to their own evidence and named owner decisions.

## References

- [Canonical PRD](prd-frontcomposer/prd-frontcomposer.md)
- [Canonical architecture](architecture-frontcomposer/architecture-frontcomposer.md)
- [Canonical UX](ux-frontcomposer/ux-frontcomposer.md)
- [Archived v6 breakdown](archive-v6/epics.md)
- [Archived sprint tracker and approved change backlog](archive-v6/sprint-status.yaml)
- [GOV-1 companion specification](spec-gov-1/spec-gov-1.md)

## Notes

- Action item (open; Product Owner + Architect + Developer + Release Owner; epic governance): GOV-1: Replace historical SHA compatibility assertions with semantic catalog profiles for every Builds selector in the defined depth-1/2 v1 graph; add exact-revision graph diff, bounded affected-module proof, policy-authorized evaluator closure, both exact-candidate handoffs, and sealed graph/policy/workflow provenance.
- Action item (open; Release Owner; epic release): REL-AI-1: Own the FR24 exact-artifact gate for unsigned release candidates, symbols, SBOM, checksums, package inventory, consumer validation, sealed manifest/readiness, durable GitHub Release evidence, NuGet.org repository-signature/content verification, and historical reconciliation.
- Action item (open; Quality/Test role for evidence; Product Owner + Architect for re-decision; epic 13): Obtain green hosted Quality evidence for the exact Fluent target identity, then record the Product Owner and Architect re-decision
- Action item (open; Architect + Release Owner; epic 11): Capture one passing provider-plus-AppHost record for the exact tested candidate under the adopted readiness and record-ref rules, then obtain the three required durable migration receipts and exact-current-main human release review without rewriting Story 11.25 history.
- Action item (open; CI maintainer; epic 12): Make the adopter-proof gates run and block: move 'Gate 2b: Adopter proof runner tests' and Gate 4a (with its pack step) out from behind unrelated Gate 2b failures, upload the result JSON on failure, select a runtime patch present for both frameworks, pin both steps as blocking in CiGovernanceTests, add a main() nonzero-exit test, and record one green Gate 4a run URL in spec-12-1.
- Action item (in-progress; Architect + Release Owner; epic 12): Return quality.yml to green without weakening the G-3 pin: realign references/Hexalith.EventStore to the evidence-bound SHA or advance the evidence through EVT-ID-1 (see E11R-AI-1), and stop bundling pinned-submodule gitlink bumps into story or spec commits.
- Action item (open; FrontComposer maintainer (Developer); epic 12): Ship adopter kit v2 before any G-6 re-proof or D-7 substitution: parameterize the adopter domain through a committed surface manifest, bind kit identity (runner and fixture digests) in the result, document the substitution procedure and required host/build settings, and require the adopter's consumer layout to be committed with its evidence.
- Action item (open; Technical Writer + Product Owner; epic 12): Reconcile the three-call path with the Story 13.1 identity requirement: document the required tenant/user source in the front-composer-shell.md Quickstart section (closes deferred-work.md:9847), propose PRD G-6/SM-1 wording of three calls plus an identity source, and rename or document the kit's identity-backed empty_registry_rendered assertion.
- Action item (open; Product Owner; epic 12): Append a dated addendum to the G-6 record: state when a later readiness candidate needs fresh adopter proof, record the role overlap behind the independent Tenants evidence, and cite the Tenants evidence at commit 04f68c60 in PRD G-6, SM-1, and OI-5.
- Action item (open; Developer; epic 12): Harden the adopter runner and fixture as one bundle: catch zlib.error/EOFError, align _valid_endpoint with Uri.TryCreate, replace asserts in the guide's hash snippet, reject non-10.x runtimes, bypass proxies for loopback probes, resolve --dotnet, pin the two exact bootstrap diagnostics in a Shell fact, and gate ProofUserContextAccessor behind a proof-only switch or make it internal.
- Action item (open; Accessibility/Stakeholder + Quality/Test roles; epic 13): Assign individuals to the existing MAN-136 checklist and record candidate-bound AT/heard-speech, actual 400-percent zoom and physical-device observations; retain unmet cases as blockers and reuse the existing accessibility result.
- Action item (open; Quality/Test + tenant-scope maintainer; epic 13): Record the candidate-revalidation trigger for the existing live two-tenant test; at that boundary provision inputs through existing infrastructure and require a zero-skip query/count/SignalR isolation run, while preserving historical proof and disclosing advisory default-lane coverage.
- Action item (open; CI maintainer; epic 15): Keep offline gates reporting when dependency governance refuses: move catalog acquisition (quality.yml:134-159) to its own job, handle an unreachable github.event.before, and make the /pushall gitlink-move path run dependency_graph.py validate before pushing; coordinate with E12R-AI-1.
- Action item (open; CLI maintainer + CI maintainer; epic 15): Harden two Epic 15 boundaries: PathUtilities.HasExcludedSegment refuses a generated segment at any position (test a project-root Generated/), and 'Upload contract diagnostics' stops publishing provider-verification.json unless the redaction scan passed.
- Action item (open; CI / governance maintainer; epic 15): Make the Gate 4 guard outcome-based (reject DisablePackageBaselineValidation, PackageValidationBaselinePath/Name, suppression-file generation, shell expansion and comments on the pack line, or assert the compared baseline package) and collapse the 14 hand-written 4.7.2 sites onto one source of truth.
- Action item (open; Shell maintainer + Technical writer; epic 15): Log and correctly word generated-fallback faults in FcCustomizationFallbackBoundary, add a release note for the FcShellOptions startup-validation change, and restore a machine-checked non-evidence IDE-parity revalidation status.
- Action item (open; Sprint tracking owner + Product Manager; epic 15): Reconcile tracking and specs: PLAN-INT-2/DOC-A/DOC-B/DOC-C aliases to done; epics.md:3990 and prd.md:731 to the 4.7.0-4.7.1-4.7.2 history; remove stale run status at docs/fluent-ui-v5-contingency.md:38; de-duplicate docs/reference/cli.md; fix the NU5104 comment; note E13R-AI-4 superseded by the evidence policy; close satisfied deferrals; give Epic 15 legacy deferrals DW ids.
- Action item (open; Scrum Master / process owner; epic 15): Record process rules: auto-commit and /pushall subjects match content and never cross story scope; one branch per story with reviewed merge resolutions; closure cites the last green hosted run or states hosted proof unavailable; add a terminal superseded sprint status; plan sealed-configuration edits as their own governed stories.
- Action item (open; MCP maintainer (Developer) + Security QA; epic 14): Bind each MCP lifecycle entry to its creating TenantId and UserId and return the hidden-unknown shape (byte-identical to an absent handle) for any other principal; add the two-tenant and two-user cases AC 14.2 #4 names to McpSecurityGovernanceTests while keeping same-scope polling green; decide whether same-millisecond sequential lifecycle handles from the shared ULID factory stay acceptable.
- Action item (open; MCP maintainer + Architect; epic 14): Make the MapFrontComposerMcp authentication requirement non-substitutable: attach an explicit RequireAuthenticatedUser policy object, assert the effective combined policy (anonymous initialize stays 401 with an appended host policy), move the Counter Test-host anonymous probes behind a documented explicit opt-out or give them a principal, and review the map-time edge cases (ordinal Development compare, synthetic-scope gate resolution, decorator bypass, missing auth services).
- Action item (open; MCP maintainer + Technical writer; epic 14): Resolve the FrontComposerMcpOptions.ApiKeys versus RequireAuthorization conflict (ship a FrontComposer MCP API-key authentication handler backed by FrontComposerMcpApiKeyCredentialStore and retire the Counter duplicate, or document that hosts must supply one) and publish a migration note for the v4.6.0 host-composition break (AllowAll rejection outside Development, required authorization, API keys) in package-and-hosting.md; coordinate with E15R-AI-5.
- Action item (open; Security QA / Test architect; epic 14): Harden the SM-4 audit: SDK-level hidden/gate-false/policy-denied/tenant-less comparisons with a visible sibling; assert HFC-MCP-UNKNOWN-TOOL; pass a Trace logger factory to McpServer.Create; exercise real AuthFailed/TenantMissing accessor paths; authenticated list+invoke through the mapped host asserting server-side injection; prove Development plus AllowAll mapping succeeds; pin reused focused tests and run AuthRedactionStressTests for the candidate.
- Action item (open; Product Owner + independent security reviewer; epic 14): Have a named human independent security reviewer ratify or reject the 2026-09-26 MCP-APP-1 acceptance (signed by an AI agent) in light of the lifecycle-isolation, substitutable-authorization and in-repo-host findings, decide whether the AC 14.1 #1 narrowing stands, and if G-7 reopens update prd.md OI-2/OI-3, D-14, accepted residuals and the FR-19 rows.
- Action item (open; Sprint tracking owner; epic 14): Close the two resolved legacy deferrals at deferred-work.md:9869 and :9873 (Counter MCP sample gates and API-key authorization) citing b7384b97; keep :10044 (Development fixed public sample key) open.
- Action item (open; Scrum Master / process owner + Developer; epic 14): Record process rules: an I or A item reaches done only with a story/spec artifact and a recorded review state; an A-class approval names a human reviewer and that reviewer's relationship to the implementing session; a framework host-composition change boots every in-repo host (Counter Test and Development) before closure, e.g. via a composition smoke test.
