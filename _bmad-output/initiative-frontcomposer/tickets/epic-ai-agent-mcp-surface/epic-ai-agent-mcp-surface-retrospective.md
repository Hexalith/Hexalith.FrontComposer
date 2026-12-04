---
title: "Epic 5 Retrospective - AI-Agent (MCP) Surface"
epic: 5
epic_title: "AI-Agent (MCP) Surface"
date: "2026-06-05"
facilitator: "Amelia (Developer)"
mode: "YOLO / autonomous"
status: "complete"
next_epic: 6
next_epic_title: "Customization & Extensibility"
---

# Team Retrospective - Epic 5: AI-Agent (MCP) Surface

> **Run mode.** This retrospective was executed autonomously. No live user input was supplied; every
> observation and decision below was synthesized from `../../archive-v6/sprint-status.yaml`, the five Epic 5 story
> files, the Epic 4 retrospective, `epics.md`, project documentation, contract artifacts, and source/tests.

## 1. Epic Review

Amelia (Developer): "Administrator, sprint-status shows all five Epic 5 stories are done, so I am
auto-confirming Epic 5 for this retrospective."

Alice (Product Owner): "The AI-agent surface now exposes generated commands, lifecycle polling,
projection resources, and skill reference material without bypassing the human-facing safety rules."

Winston (Architect): "The important result is boundary discipline. MCP now has explicit contracts
for command invocation, lifecycle snapshots, resource reads, fail-closed security, and schema
negotiation before side effects."

### Delivery Summary

| Metric | Result |
|---|---|
| Stories completed | 5 / 5 |
| Retrospective status before this run | `optional` |
| Primary delivery | FC-MCP-TOOLS, FC-MCP-LIFECYCLE, FC-MCP-RESOURCES, FC-MCP-SECURITY, and FC-MCP-SCHEMA v1 contracts and pins |
| Production incidents | None recorded |
| Production source churn | Bounded: Story 5.1 fixed MCP identity fallbacks; Story 5.4 fixed hidden-tool oracle behavior; Stories 5.3 and 5.5 were largely confirm-and-pin |
| Release build evidence | Each implementation story recorded a clean Release build |
| Test-lane caveat | Exact solution-level VSTest remained locally socket-blocked; story records used focused lanes and xUnit v3 in-process fallback evidence |
| MCP fallback evidence trend | MCP in-process fallback grew from 306/306 in Story 5.1 to 358/358 in Story 5.5 |

### What Went Well

1. **Contract-first MCP delivery worked.** Every story recorded a v1 contract artifact before or
   alongside tests, making command-tool ordering, lifecycle shape, resource grammar, fail-closed
   behavior, and schema taxonomy reviewable.

2. **Identity hardening closed a real risk.** Story 5.1 removed GUID and `Activity.TraceId`
   fallbacks from MCP command identity. `MessageId`, `CommandId`, and `CorrelationId` now come from
   `IUlidFactory`, and rejected caller-supplied identity stops before allocation or dispatch.

3. **Hidden-equivalent security became consistent.** Story 5.4 fixed the hidden-tool name oracle and
   pinned parity across absent, tenant-hidden, policy-hidden, and auth-failed paths. Story 5.5 then
   preserved that precedence over schema diagnostics.

4. **Schema negotiation is placed before side effects.** Story 5.5 proved incompatible or stale
   schema decisions stop before command construction, ULID allocation, lifecycle tracking, dispatch,
   projection query, or render work.

5. **Resource boundaries are clearer than the epic shorthand.** Story 5.3 resolved projection URIs
   to the generated grammar `frontcomposer://<bounded-context>/projections/<projection-name>` and
   kept skill resources under the reserved `frontcomposer://skills/` prefix.

### Challenges And Growth Areas

1. **File List drift still recurred.** Story 5.1 needed review-side File List corrections, and Story
   5.5 had a critical review finding because four E2E/QA deliverables were missing from the File
   List while the reconciliation task was marked complete.

2. **Local exact test execution remains environment-sensitive.** The exact solution-level test lane
   repeatedly hit local socket restrictions before test execution. Fallback evidence is strong, but
   the project still needs a clearer local/CI evidence convention for these cases.

3. **Brownfield comments and historical story labels add investigation noise.** Story 5.5 explicitly
   preserved older review labels in code comments because the behavior was correct. The team should
   clean misleading comments opportunistically when nearby code is already touched.

4. **Documentation lagged the final contracts.** The implementation settled the projection resource
   URI grammar and lifecycle retry wire shape, but generated project docs still carried the older
   shorthand until the post-retro documentation audit below.

## 2. Previous-Retro Follow-Through

| Epic 4 action | Epic 5 evidence | Status |
|---|---|---|
| E4-AI-1: add a story-file File List reconciliation check before review promotion | File List drift recurred in Stories 5.1 and 5.5, including one critical review finding | Not solved |
| E4-AI-2: strengthen identity-invariant tests so constant factories cannot hide regeneration bugs | Story 5.1 used stronger identity allocation pins and Story 5.5 proved schema mismatch stops before `IUlidFactory.NewUlid` | Completed |
| E4-AI-3: keep command safety docs aligned with FC-CNC, FC-AUTH, and FC-RETRY implementation | Epic 5 preserved those command safety boundaries; post-retro audit corrected MCP-specific doc drift | Completed in this run |
| E4-AI-4: add MCP invocation ordering notes to Story 5.1 before development | Story 5.1 named admission, schema negotiation, validation, derivable injection, dispatch, and lifecycle tracking order | Completed |
| E4-AI-5: clean up stale story-number comments only when touching nearby code | Historical labels remain in MCP schema code comments; no behavior risk, but the cleanup pattern is not yet established | In progress |

## 3. Key Learnings

- **MCP is not a separate safety universe.** Agent calls must reuse the same security and identity
  invariants as generated human workflows, then add protocol-specific redaction and schema gates.
- **Opaque failure shape is a product feature.** The hidden-equivalent envelope prevents agents from
  learning whether a command exists, whether a tenant has it, or whether a schema mismatch would have
  happened.
- **Schema compatibility must be data-driven.** Story 5.5 correctly ignores caller-supplied
  compatibility booleans and derives additive/warning/breaking decisions from schema snapshots.
- **Resource URI grammar is a contract, not an example.** The generated projection resource grammar
  needs to be used consistently in docs, tests, and agent guidance.
- **Review automation needs to check evidence hygiene.** File List drift is now a repeated process
  defect across Epics 3, 4, and 5.

## 4. Next Epic Preparation - Epic 6

Epic 6 covers customization and extensibility: Level-2 projection templates, Level-3 field slots,
Level-4 full-view overrides, and override accessibility safety diagnostics.

### Dependencies From Epic 5

| Dependency | State | Preparation decision |
|---|---|---|
| Schema fingerprint integrity | Stable with dual v1 algorithms | Epic 6 must not alter `CanonicalSchemaMaterial`, fingerprint algorithms, or generated manifest compatibility unless it owns baseline regeneration |
| Projection resource URI grammar | Clarified and documented in this run | Customization work should preserve generated projection descriptors and not introduce alternate MCP projection URI forms |
| Skill-corpus resource rules | Agent-reference-only and reserved `frontcomposer://skills/` prefix pinned | Any Epic 6 skill docs must keep front matter, agent-reference section, and snippet/reference validation intact |
| Fail-closed resource visibility | Mandatory for projection reads, bypassed by skill references by design | Override rendering must not weaken tenant/resource visibility checks or create a backdoor around projection gates |
| Evidence hygiene | Still weak | Epic 6 should treat File List reconciliation as a review gate, not an optional checklist item |

### Critical Path

1. **Define override resolution precedence before implementing Level-2 and Level-4 together.**
   Owner: Architect + Developer.
   Success criteria: tests and story notes prove deterministic precedence when templates and full-view
   overrides both exist.

2. **Keep customization diagnostics independent of MCP resource security.**
   Owner: Architect.
   Success criteria: HFC1050-HFC1055 validate override accessibility without changing MCP projection
   visibility or skill-resource bypass semantics.

3. **Make File List reconciliation mechanical before Epic 6 review promotion.**
   Owner: QA automation maintainer.
   Success criteria: changed files are compared against the story File List before review, and the
   review does not need to add missing implementation or test deliverables.

4. **Update agent-facing docs when Epic 6 introduces new customization guidance.**
   Owner: Technical Writer.
   Success criteria: any new skill-corpus resource continues to serve only the `agent-reference`
   section and carries valid public API references.

## 5. Action Items

| ID | Category | Action | Owner | Success criteria |
|---|---|---|---|---|
| E5-AI-1 | Process | Add an automated File List reconciliation check to story completion/review promotion | QA automation maintainer | A changed-file list is generated and compared to the story File List before review |
| E5-AI-2 | Documentation | Keep MCP docs aligned with FC-MCP-RESOURCES and FC-MCP-LIFECYCLE wire contracts | Technical Writer | Project docs use `frontcomposer://<bounded-context>/projections/<projection-name>` and nested `retry.retryAfterMs` / `retry.maxLongPollMs` |
| E5-AI-3 | Testing | Preserve hidden-equivalent and schema-before-side-effect pins in every MCP-adjacent change | Test Architect | New MCP changes cannot expose hidden names or run allocation/dispatch/query before schema gates |
| E5-AI-4 | Architecture | Record Epic 6 override precedence and accessibility diagnostic boundaries before implementation | Architect | Story 6.1/6.3/6.4 notes name precedence, diagnostics, and non-goals |
| E5-AI-5 | Maintenance | Clean stale historical story labels only when editing nearby MCP code | Developer | Nearby touched comments use current contract names without unrelated churn |

## 6. Significant Discovery Check

No discovery invalidates Epic 6. The customization epic can proceed, but it should carry two lessons
from Epic 5: generated protocol shapes must be treated as public contracts, and evidence hygiene
needs automation because manual File List reconciliation has failed repeatedly.

## 7. Readiness Assessment

| Dimension | Status |
|---|---|
| Story completion | Ready: 5/5 Epic 5 stories done |
| Testing and quality | Ready with caveat: Release builds and focused fallback lanes are green; exact local solution-level test command remains socket-blocked in this environment |
| Deployment/release | Library/package surface changed through contracts, tests, and bounded MCP source fixes; no separate service deployment applies |
| Stakeholder acceptance | Ready by story review evidence: all Epic 5 reviews ended with 0 critical/high issues after auto-fixes |
| Technical health | Ready for Epic 6, with File List reconciliation and doc synchronization now explicit follow-up items |

## 8. Documentation Verification And Updates

The following documentation was reviewed after the retrospective against current code, story records,
and contracts. Updates were applied only where a discrepancy or adopter-facing omission was verified.

| Document | Verification | Decision |
|---|---|---|
| `_bmad-output/project-docs/architecture.md` | Described projection MCP resources with the old `frontcomposer://<context>/<projection>` shorthand; code and FC-MCP-RESOURCES v1 use `frontcomposer://<bounded-context>/projections/<projection-name>`. It also described fingerprints as canonical-JSON-only, while v1 supports canonical JSON and SourceTools blob algorithms. | Updated |
| `_bmad-output/project-docs/api-contracts.md` | Resource URI table used the old projection shorthand; lifecycle output listed top-level retry fields, but FC-MCP-LIFECYCLE v1 nests them under `retry`; schema header wording omitted the dual supported v1 algorithms. | Updated |
| `_bmad-output/project-docs/data-models.md` | `SchemaFingerprint` was described as canonical-JSON-only; code exposes both `Sha256CanonicalJsonV1` and `Sha256SourceToolsBlobV1`, and schema negotiation supports both. | Updated |
| `_bmad-output/initiative-frontcomposer/archive-v6/epics.md` | Epic 5 FR/AC text still used the old projection URI shorthand and top-level lifecycle retry fields after the v1 contracts settled the actual wire forms. | Updated |
| `_bmad-output/project-context.md` | MCP server rules used the old projection URI shorthand, and fingerprint rules still implied canonical-JSON-only fingerprints. This context is consumed by agents, so the corrected grammar and dual-algorithm rule matter. | Updated |
| `_bmad-output/project-docs/component-inventory.md` | MCP public/registration type list already includes the relevant MCP invoker, reader, tracker, negotiator, gates, and options without stale URI or lifecycle wire-shape claims. | No update |
| `_bmad-output/project-docs/deployment-guide.md` | MCP setup instructions only say to register fail-closed gates and map the endpoint; no drift found against current `AddFrontComposerMcp` / `MapFrontComposerMcp` shape. | No update |
| `docs/skills/frontcomposer/mcp/tools-resources-lifecycle.md` | Agent-reference text is intentionally high level and does not state the outdated projection URI or lifecycle retry field shape. | No update |
| `docs/skills/frontcomposer/security/tenant-and-policy-boundaries.md` | Current guidance matches Story 5.1/5.4 server-controlled identity and fail-closed tenant ownership. | No update |
| `docs/skills/frontcomposer/mcp/projection-markdown.md` | Current guidance focuses on consuming renderer output and bounded Markdown, matching implementation. | No update |
| `README.md` | Only title and one-line product description; no outdated Epic 5 API/configuration instructions. | No update |
| `samples/Counter/Counter.Web/README.md` | Tenant/user context note is about sample hosting and future production hardening, not the Epic 5 MCP wire contract; no verified mismatch from this retro. | No update |

## 9. Closure

Amelia (Developer): "Epic 5 is reviewed and ready to close. The MCP surface now has command,
lifecycle, resource, security, and schema contracts with tests that preserve the side-effect and
redaction boundaries."

Murat (Test Architect): "The runtime risk is well covered. The process risk is evidence drift. File
List reconciliation needs to become mechanical in Epic 6."

Paige (Technical Writer): "The doc audit is bounded. We updated only files where the live code and
contracts proved the published guidance was incomplete or stale."
