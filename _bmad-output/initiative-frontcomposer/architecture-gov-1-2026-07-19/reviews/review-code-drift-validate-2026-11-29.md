# Companion Consistency & Brownfield Code-Drift Review — GOV-1 Spine Validation

- **Date:** 2026-11-29
- **Lens:** Companion Consistency & Brownfield Code-Drift (ad-hoc lens for `/bmad-architecture validate` Reviewer Gate)
- **Target Spine:** `_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md` (1,652 lines; LF-normalized SHA-256 `b26a74f574e7ec622c42793c40a22f4b9e8b846dea4bfce9e10d11fb1826b79c`, Git blob `ca476d8472785e05dc51345920fb331fa89b35cc`)
- **Evaluated Repository HEAD:** `3534155e6721b5f8b8ae2f8f7527eddba150ca6b` (`2026-11-29 13:01:28 +0100`) plus working-tree edits on 13 tracked planning/contract/implementation files
- **Verdict:** **REVISE (Companion & Brownfield Reconciliation Required)** — **0 Critical, 4 High, 8 Medium, 2 Low** (14 findings total)

## Executive Summary

The 2026-11-29 `ARCHITECTURE-SPINE.md` core mechanism is internally coherent and resolves the major November 21 spine contradictions (AD-5 raw-vs-canonical digest rules, AD-12/AD-13 4-member wire caller vs. 3-member policy lookup, AD-12a two-revision transition, AD-15 Priority 1–6 precedence and deferred sentinel schema, AD-18 verified skipped-publisher representation, stage-scoped G-8 conformance equality map, G-8 CI evidence retention aligned with PRD §7, and owner-count approval protocol). All 9 working-tree governance-source digests match `spec-17-1` (`Source digests after the 2026-11-29 readiness reconciliation`), all AD-5 and AD-13 golden vectors reproduce bit-for-bit, and `SPEC.md` / `owner-decisions.md` now reflect the dated November 19/29 receipts.

However, **4 High** and **8 Medium** drift/contradiction issues remain across the spine, its modified companions, and the brownfield repository at HEAD `3534155e`:

1. **Legacy cross-repository "split reusable" topology wording** still survives in normative clauses of `FC-DEP-1` (`Decision 16`, `Decision 19`, `Unresolved Owner Decisions`, `Consequences`) and `epics.md` (`EXT-BUILDS-1` / GOV-1 ACs), directly contradicting Spine AD-19 and the 2026-11-19 FrontComposer same-repository Trusted Publishing amendment (`CD-01`).
2. **Four post-2026-11-19 release tags (`v6.0.1`, `v6.1.0`, `v6.2.0`, `v6.3.0`)** and commits citing `"published 6.0.1 / 6.1.0 / 6.2.0"` (`PUBLISHED_BASELINE_VERSION = "6.2.0"`) exist in Git after the 2026-11-19 09:36/09:40 UTC NC-35 literal-`false` stop observation, yet Spine L82, the nonconformance register, PRD, addendum, GOV-1 story, and `owner-decisions.md` all stop at `v6.0.0` (14 missing tags instead of 18) (`CD-02`).
3. **Pre-2026-11-19 halt/NC-35/runbook-approval status and unconditional two-PR conformance wording** persist in `spec-g8-split-publisher-credential-contract.md`, `gov-1`, `FC-DEP-1`, `g2-request`, and `epic-17-context.md` (`CD-03`).
4. **`.github/workflows/release-publish.yml` is omitted from `FALLBACK_INVALIDATION_FILES`** in both Spine AD-12 L505–509 and `eng/release_evidence.py` L157–175 (while present in `RELEASE_DEFINITION_FILES` at `eng/release_evidence.py:132`), leaving the protected same-repository publisher workflow out of the fallback invalidation file set (`CD-04`).
5. **Five runtime-architecture companion findings from the 2026-11-21 validation report** (schema fingerprints/negotiation, quickstart registration, active navigation, `QueryRequest` 3.0.0 target, diagnostic ID bands) remain unresolved in `_bmad-output/project-docs/architecture.md` and `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` (`CD-10`–`CD-13`), alongside stale spine links to November 17/19 receipts (`CD-05`), two brownfield code-vs-spine contract drifts (`CD-06`, `CD-07`), and stale `61dcd07f`/`053b2008` snapshots (`CD-08`, `CD-09`).

---

## Severity Summary

| Severity | Count | Finding IDs |
| --- | --- | --- |
| **Critical** | 0 | — |
| **High** | 4 | `CD-01`, `CD-02`, `CD-03`, `CD-04` |
| **Medium** | 8 | `CD-05`, `CD-06`, `CD-07`, `CD-08`, `CD-09`, `CD-10`, `CD-11`, `CD-12` |
| **Low** | 2 | `CD-13`, `CD-14` |
| **Total** | **14** | |

---

## Part 1 — Companion Contradictions (Spine vs. Planning, Contract, and Spec Companions)

### `CD-01` `[High]` — Normative `FC-DEP-1` and `epics.md` clauses still specify the superseded cross-repository "split reusable" topology

- **Spine authority:** `_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md` L86–135 (`FrontComposer Trusted Publishing amendment — 2026-11-19`) and AD-19 L1216–1218: FrontComposer owns both workflows (`.github/workflows/release.yml` runs the secretless builder; same-repository `.github/workflows/release-publish.yml` runs the protected publisher under `production`), while `Hexalith.Builds` supplies owner-accepted pinned implementation actions (`EXT-BUILDS-1`). Cross-repository Builds `domain-release.yml` is historical only because NuGet.org Trusted Publishing rejects cross-repository `job_workflow_ref` (`spec-g8-split-publisher-credential-contract.md` L17, L65).
- **Contradicting companions (both modified in working tree):**
  - `_bmad-output/contracts/shared-catalog-dependency-governance-2026-07-19.md`:
    - L154 (Decision 16): `"predecessor, not evidence that the split reusable exists."`
    - L170–172 (Decision 19): `"`split-publication-v1` contains exactly one secretless `build-publication-candidate` role and one protected candidate-free `publish-publication-candidate` role **in the selected immutable reusable**."`
    - L216–217 (`Current Identities`): `"Future split revision: EXT-BUILDS-1. It is the owner-accepted immutable `split-publication-v1` successor required by decisions 16 and 19, and it does not yet exist."`
    - L223: `"That job is not the split reusable of decision 19 (nonconformance register NC-34)."`
    - L235–236 (`Unresolved Owner Decisions`): `"Hexalith.Builds owner and Release Owner acceptance of the immutable split-reusable successor (EXT-BUILDS-1, which does not yet exist) entering AD-16 lineage remains open."`
    - L257 (`Consequences`): `"until the split reusable, owner decisions, incident runbook..."`
    - (Meanwhile, the bottom amendment at L324–326 states the FrontComposer same-repository publisher + Builds actions design, creating an internal contradiction inside `FC-DEP-1`.)
  - `_bmad-output/initiative-frontcomposer/archive-v6/epics.md`:
    - L666: `"lineage predecessor, not the split-reusable revision."`
    - L3112: `"| EXT-BUILDS-1 | External dependency | Hexalith.Builds owner accepts an immutable split-reusable revision before FrontComposer activation. |"`
    - L3195: `"the Hexalith.Builds owner and Release Owner must accept a later immutable split-reusable revision into that lineage before FrontComposer activates it."`
    - (Directly contradicts `epics.md` Story 17.3 L4221–4238, which explicitly forbids `"cross-repository two-job Builds reusable substitution"`.)
- **Impact:** Implementers and `GOV-ACCEPT-2` reviewers reading `FC-DEP-1` Decisions 16/19 or `epics.md` L3112/L3195 receive the rejected cross-repository Builds reusable architecture instead of the selected same-repository OIDC + pinned Builds actions design.

---

### `CD-02` `[High]` — Four post-2026-11-19 release tags (`v6.0.1`–`v6.3.0`) and published baselines contradict the halt narrative and NC-36 / G-1 inventory across Spine and companions

- **Observed repository truth at HEAD `3534155e`:**
  - Git contains four release tags created *after* the 2026-11-19 `09:36:24Z` / `09:40:24Z` UTC NC-35 literal-`false` stop observation (`nonconformance-register-2026-09-08.md` L85–100):
    - `v6.0.1` → `c1aea1732d3ce2dca299f1d9aa5ce709958ba87d` (`2026-11-19 16:49:19 +0100` / `15:49:19Z`)
    - `v6.1.0` → `0e109f103a874d2486baa3bea4be6962a6925828` (`2026-11-23 01:59:16 +0100`)
    - `v6.2.0` → `6a349b8241517b6309f78a7886aba8fda2622f2b` (`2026-11-25 15:13:11 +0100`)
    - `v6.3.0` → `1df797a868fc6c5fe29c6610ae91d1e1f6cd234d` (`2026-11-28 11:20:42 +0100`)
  - Repository commits explicitly confirm NuGet publication of those lines:
    - `313c907e`: `fix(release): advance package validation to published 6.0.1`
    - `13bc0732`: `fix(release): plan v6.2 against the published 6.1.0 API baseline`
    - `74320c80`: `build(release): Plan the v6.3 line against published 6.2.0`
  - `Directory.Build.targets` L5 (`<FrontComposerPackageValidationBaselineVersion ...>6.2.0`) and `eng/release_compatibility.py` L17 (`PUBLISHED_BASELINE_VERSION = "6.2.0"`) validate against published `6.2.0`.
- **Contradicting Spine and companion text:**
  - `ARCHITECTURE-SPINE.md` L82: cites only `"the post-halt publications v4.5.0 through v6.0.0"` and treats the November 19 `09:36`/`09:40 UTC` readbacks as the terminal stop observation.
  - `_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/nonconformance-register-2026-09-08.md` L49 (NC-36) and L85–100 (NC-35): records only `v4.5.0` through `v6.0.0` with no record of `v6.0.1`, `v6.1.0`, `v6.2.0`, `v6.3.0`, or whether `HEXALITH_RELEASE_PUBLISH_ENABLED` was re-enabled after 2026-11-19T09:40Z.
  - `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md` L19, L34 (G-1: `"fourteen known missing tags from v4.2.0 through v6.0.0"`), L39 (G-8), L492 (FR-24), L633 (SM-2), L659 (§10): all cite 14 tags through `v6.0.0` (actual Git tag count `v4.2.0`–`v6.3.0` is **18** tags).
  - `_bmad-output/initiative-frontcomposer/prd-addendum-2026-09-08/prd-addendum-2026-09-08.md` L18, L25; `_bmad-output/implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md` L86; `_bmad-output/initiative-frontcomposer/g2-hexalith-builds-inline-pre-publish-gate-request.md` L181; `_bmad-output/initiative-frontcomposer/owner-decisions.md` L13: all stop at `v6.0.0`.
- **Impact:** Governance records understate post-halt publications by four versions (`v6.0.1`–`v6.3.0`), understate G-1's missing-tag count (14 vs. 18), and imply the 2026-11-19 09:40 UTC literal-`false` stop held continuously when subsequent legacy releases occurred without a recorded exception or re-enable decision. (Story 17.14 in `epics.md` L4545 partially mitigates scope via `"and any later release present at execution"`, but NC-35/NC-36 and the Spine/PRD/register require truthful current observations.)

---

### `CD-03` `[High]` — Stale pre-2026-11-19 halt/runbook status and unconditional two-PR conformance wording remain in companion specs

- **1. Unconditional two-PR conformance requirement contradicting the 2026-11-29 owner-count protocol:**
  - **Spine authority:** `ARCHITECTURE-SPINE.md` Deferred L1605–1639 (and `prd.md` L39/L590, `architecture.md` L389–398, `epics.md` L4439–4450, `SPEC.md` L50) defines single-owner (`len(release_owner_logins) == 1`: **one** non-squashed protected-main PR with a GitHub-verified sole-owner commit signature) vs. multi-owner (`len >= 2`: **two** PRs with distinct author/approver).
  - **Contradicting companion:** `_bmad-output/implementation-artifacts/spec-g8-split-publisher-credential-contract.md` L55 still requires: `"Complete GOV-B through GOV-J and the two protected-main conformance PRs under the selected policy. Use a PR author distinct from the authorized Release Owner for the packet requiring that owner's approval."`
- **2. Stale pre-2026-11-19 NC-35 (`true` read) and unapproved-runbook claims in modified companions:**
  - **Spine authority:** `ARCHITECTURE-SPINE.md` L82 (and `nonconformance-register-2026-09-08.md` L85–100, `architecture.md` L380/L403, `prd.md` L19/L39, `owner-decisions.md` L13/L15) records the 2026-11-19 authenticated literal-`false` NC-35 observation and the 2026-11-17 tabletop + 2026-11-29 digest-bound runbook approval.
  - **Contradicting companions (modified in working tree):**
    - `_bmad-output/implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md`: L54 (`"the halt is currently not in effect (NC-35, NC-36)"`), L158–160 (unchecked task: `"Set HEXALITH_RELEASE_PUBLISH_ENABLED to literal false and capture an authenticated API observation"`), L210 (`"Apply and verify the literal-false emergency stop | Open. The authenticated read at 2026-11-16T15:55:29Z returned literal true"`).
    - `_bmad-output/contracts/shared-catalog-dependency-governance-2026-07-19.md`: L229–238 (still lists both the literal-`false` stop read AND the incident runbook/target approval as `"remains open"`), L258 (`"Observation 2026-11-16: the halt is not in effect"` without the 2026-11-19 observation).
    - `_bmad-output/initiative-frontcomposer/g2-hexalith-builds-inline-pre-publish-gate-request.md`: L55–56 (`"the halt is currently not in effect"`), L175–176 (`"Observation 2026-11-16: the halt is not in effect"`), L218–221 (still lists both setting the gate to `false` and approving the incident runbook/targets under `Unresolved Owner Decisions`).
    - `_bmad-output/initiative-frontcomposer/archive-v6/epic-17-context.md`: L7 cites only the 2026-11-16 `true` read without mentioning the 2026-11-19 literal-`false` receipt.
- **Impact:** Downstream stories (`17.10`, `17.11`, `17.12`) reading these modified companions see contradictory prerequisites for PR count, NC-35 stop status, and runbook approval status.

---

### `CD-04` `[High]` — Spine AD-12 and `eng/release_evidence.py` omit `.github/workflows/release-publish.yml` from `FALLBACK_INVALIDATION_FILES`

- **Spine text (`ARCHITECTURE-SPINE.md` AD-12 Bindings, L505–509):**
  `"The policy, .github/workflows/ci.yml, .github/workflows/release.yml, eng/dependency_graph.py, eng/dependency_handoff.py, eng/workflow_source_closure.py, eng/release_contract.py, and eng/release_prepublish.py are members of both RELEASE_DEFINITION_FILES and FALLBACK_INVALIDATION_FILES; both lists are owned by eng/release_evidence.py and pinned by a Governance fixture."`
- **Actual codebase (`eng/release_evidence.py` L129–175):**
  - `RELEASE_DEFINITION_FILES` (L129–150) **includes** `".github/workflows/release-publish.yml"` (L132).
  - `FALLBACK_INVALIDATION_FILES` (L157–175) **omits** `".github/workflows/release-publish.yml"`.
- **Contradiction & security-boundary gap:** Under the 2026-11-19 FrontComposer Trusted Publishing amendment (Spine L100–134, AD-17 L1082, AD-18 L1103, AD-19 L1216–1218), `.github/workflows/release-publish.yml` is the protected same-repository publisher workflow that executes attestation/fallback verification and exchanges OIDC credentials. While `workflow_definition` in AD-9/AD-17 binds `release.reusable`, omitting `release-publish.yml` from `FALLBACK_INVALIDATION_FILES` in both Spine L505–509 and `eng/release_evidence.py:157–175` breaks symmetry with `RELEASE_DEFINITION_FILES` (L132) and leaves the Spine's own AD-12 binding list out of date with the November 19 topology. (Additionally, NC-15 remains open: the Governance pin fixture claimed in L508–509 is not yet implemented.)

---

### `CD-05` `[Medium]` — `ARCHITECTURE-SPINE.md` Deferred links point to superseded November 17 / November 19 receipts instead of November 29 receipts

- **Locations in `ARCHITECTURE-SPINE.md`:**
  - L1482 (`Deferred — Incident preservation and recovery`): cites `"On November 17 the owner approved the revised runbook and its tabletop"` and links `[Runbook approval](../../../implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md#final-revised-runbook-approval-and-completion-receipt--2026-11-17)`.
  - L1483 (`Deferred — Source review and conformance`): links `[Source digest record](../../../implementation-artifacts/spec-17-1-reconcile-publication-governance-sources.md#source-digests-for-the-2026-11-19-trusted-publishing-amendment)` (five snapshots behind the current table at `spec-17-1` L570–584).
- **Updated companion consensus:** `_bmad-output/planning-artifacts/architecture.md` L403, `_bmad-output/planning-artifacts/prd.md` L35/L39/L661, `_bmad-output/planning-artifacts/prd-addendum-2026-09-08.md` L27/L54, `_bmad-output/planning-artifacts/epics.md` L4489, `_bmad-output/implementation-artifacts/gov-1-...md` L211, `_bmad-output/implementation-artifacts/epic-17-context.md` L56, [November 29 specification, line 90](https://github.com/Hexalith/Hexalith.FrontComposer/blob/4f25290026aa93e7c73ef90184bce86bb794d7eb/_bmad-output/specs/spec-gov-1/SPEC.md#L90), and `owner-decisions.md` L15 all link the November 29 digest-bound replacement runbook receipt (`#revised-runbook-approval-and-verification-confirmation--2026-11-29`) and the November 29 source-digest table (`#source-digests-after-the-2026-11-29-readiness-reconciliation`).
- **Impact:** Following the spine's Deferred links directly leads `GOV-ACCEPT-1/2` reviewers to superseded digests (`ARCHITECTURE-SPINE.md` SHA-256 `4e12f409...` from 2026-11-19 instead of `b26a74f5...` from 2026-11-29) and a superseded runbook receipt.

---

### `CD-10` `[Medium]` — Unresolved 2026-11-21 companion finding: Schema fingerprints & MCP negotiation overstate blocking and omit SourceTools algorithm

- **Companion file:** `_bmad-output/project-docs/architecture.md` L341, L350 (carried unresolved from `validation-report-2026-11-21.md` L59).
- **Actual code at HEAD `3534155e`:**
  - L341 states: `McpSchemaNegotiator classifies client/server fingerprint pairs (Exact / CompatibleAdditive / CompatibleWarning / Incompatible) and blocks side-effects on mismatch.` In `src/Hexalith.FrontComposer.Mcp/Schema/SchemaNegotiation.cs` L188–239, `Exact` (L195), `CompatibleWarning` (L219), and `CompatibleAdditive` (L229) all return `AllowsSideEffects: true`; only `Incompatible` (L185, L238) blocks side effects (`false`).
  - L350 documents only `CanonicalSchemaMaterial` (`System.Text.Json` source-gen) and omits the `netstandard2.0` SourceTools text-builder implementation in `src/Hexalith.FrontComposer.SourceTools/Transforms/SchemaFingerprintTransform.cs` L252–279, L344–364.

---

### `CD-11` `[Medium]` — Unresolved 2026-11-21 companion finding: Quickstart registration and active navigation contradict Shell source

- **Companion file:** `_bmad-output/project-docs/architecture.md` L70–72, L76 (carried unresolved from `validation-report-2026-11-21.md` L60–61).
- **Actual code at HEAD `3534155e`:**
  - **Quickstart (`L70`):** Claims `AddHexalithFrontComposerQuickstart()` registers `"the command/query services (a stub wrapped by AuthorizingCommandServiceDecorator)"`. In `src/Hexalith.FrontComposer.Shell/Extensions/ServiceCollectionExtensions.cs` L243–259 and L753–772, Quickstart/Shell registers only `ICommandService` / `ICommandServiceWithLifecycle` (and observations); `IQueryService` is registered by `AddHexalithEventStore(...)` in `src/Hexalith.FrontComposer.Shell/Extensions/EventStoreServiceExtensions.cs` L118.
  - **Active navigation (`L76`):** Claims `"the registered route that is the longest segment-prefix of the current URL renders with NavLinkMatch.Prefix and every other item with NavLinkMatch.All"`. In `src/Hexalith.FrontComposer.Shell/Components/Layout/FrontComposerNavigation.razor`, `NavLinkMatch` appears **0** times; active state is computed via `RecomputeActiveNavHref` / `IsHrefActive` / `IsContextActive` (`FrontComposerNavigation.razor.cs` L109, L446–466) and emitted as `aria-current="@(... ? "page" : null)"` and `data-active` (`FrontComposerNavigation.razor` L21, L30, L80, L88–90, L155, L163).

---

### `CD-12` `[Medium]` — Unresolved 2026-11-21 companion finding: `QueryRequest` flat API still documented as "removal targeted for `3.0.0`" at `v6.3.0`

- **Companion files:** `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` L44 and `_bmad-output/project-docs/architecture.md` L353 (carried unresolved from `validation-report-2026-11-21.md` L62).
- **Actual code at HEAD `3534155e`:** Both companions state `"throughout 2.x, with removal targeted for 3.0.0"`, while `src/Hexalith.FrontComposer.Contracts/Communication/QueryRequest.cs` L12–13 and L111–333 still expose the `[Obsolete(LegacyMessage, error: false, DiagnosticId = "HFC0001")]` flat API and repository tags have reached `v6.3.0`.

---

### `CD-13` `[Low]` — Unresolved 2026-11-21 companion finding: Diagnostic ID two-band summary omits `HFC0001` and `HFC4001`

- **Companion file:** `_bmad-output/project-docs/architecture.md` L355 (carried unresolved from `validation-report-2026-11-21.md` L63).
- **Actual code at HEAD `3534155e`:** L355 summarizes `"Build-time HFC1xxx, runtime HFC2xxx"`, omitting `HFC0001` (`QueryRequest.cs:13`) and `HFC4001` (`FcDiagnosticIds.cs:600`, `SchemaNegotiation.cs:26`) and not linking the executable `docs/diagnostics/diagnostic-registry.json` (which allocates IDs across `HFC0xxx`, `HFC1xxx`, `HFC2xxx`, and `HFC4xxx`).

---

### `CD-14` `[Low]` — Spine McpCli banner refers to absent sections, `companions:` frontmatter is incomplete, and `gov-1` frontmatter date is stale

- `_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md` L42: The Story 5.11 McpCli banner states `"Generated command tools, projection/skill resources and lifecycle subscriptions below are historical migration sources"`, copy-pasted from `architecture.md` L13 / `prd.md` L12; none of those MCP surfaces appears below in this GOV-1 build-substrate spine.
- `ARCHITECTURE-SPINE.md` L34–37: `companions:` lists only 3 files (`architecture.md`, `FC-DEP-1`, `g2-request`), omitting `prd.md`, `prd-addendum-2026-09-08.md`, `gov-1-validate-...md`, `nonconformance-register-2026-09-08.md`, `SPEC.md`, and `owner-decisions.md`.
- `_bmad-output/implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md` L3: Frontmatter still reads `updated: 2026-11-16` despite working-tree edits on 2026-11-29.

---

## Part 2 — Brownfield Implementation Gaps & Factual Accuracy Checks (HEAD `3534155e`)

### `CD-06` `[Medium]` — Untracked brownfield contract drift: `eng/dependency_graph.py` still uses 3-tuple logical diff keys with silent overwrite (violates amended AD-4 / AD-8)

- **Spine requirement:** `ARCHITECTURE-SPINE.md` AD-4 L185–186 and AD-8 L289–295 require logical diff edges keyed by the **4-tuple** `(depth, owner_repository, path, repository)` (serialized in `changes[*].key` as `{depth, owner_repository, path, repository}`) with **fail-closed** rejection of duplicate logical keys, so root self-references across depth 1 and depth 2 do not collide.
- **Actual code at HEAD `3534155e` (`eng/dependency_graph.py` L861–865, L950):**
  - `_logical_edge_map` (L861–865) builds a dict comprehension keyed by the **3-tuple** `(edge["owner_repository"], edge["path"], edge["repository"])` — silently overwriting any depth-1/depth-2 collision instead of failing closed!
  - `diff_graphs` (L950) serializes `"key": {"owner_repository": key[0], "path": key[1], "repository": key[2]}` (missing `"depth"`).
- **Register tracking gap:** Neither `nonconformance-register-2026-09-08.md` nor `ARCHITECTURE-SPINE.md` flags this open brownfield deviation as an implementation nonconformance row.

---

### `CD-07` `[Medium]` — Brownfield contract drift: AD-12a `consumer_projection_transition` allows identical `owner_commit` in code while Spine requires a distinct `owner_commit`

- **Spine requirement (`ARCHITECTURE-SPINE.md` AD-12a, L539–540):**
  `"`to` is another complete projection for the same consumer **with a distinct owner commit**."`
- **Actual code at HEAD `3534155e` (`eng/dependency_graph.py` L2811–2814):**
  ```python
  if all(target[key] == current[key] for key in (
      "owner_commit", "root_selectors_sha256", "consumer_configuration_sha256",
  )):
      raise GraphError("transition requires distinct committed projection endpoints")
  ```
- **Drift:** The implemented validator permits a transition where `target["owner_commit"] == current["owner_commit"]` whenever `root_selectors_sha256` or `consumer_configuration_sha256` changes (for example, a Builds-only or consumer-config-only transition without advancing Platform). Either Spine AD-12a L539–540 should be relaxed to match the implemented endpoint-distinctness rule (which supports Builds/config transitions) or `eng/dependency_graph.py:2811–2814` must be tightened to enforce distinct `owner_commit`.

---

### `CD-08` `[Medium]` — Stale `61dcd07f` / `a9e755da` / `5.4.0` / `5.0.0` brownfield snapshots in Spine and companions contradict HEAD `3534155e`

- **Observed HEAD `3534155e` (48+ commits past `61dcd07f`):**
  - `python3 eng/dependency_graph.py validate --commit 3534155e6721b5f8b8ae2f8f7527eddba150ca6b` **PASSES** (`ok: true`, `76` edges, `9` selectors validated), using a newly staged `consumer_projection_transition` in `eng/dependency-graph-policy.json` (from Platform `d72ec18a`/Builds `55d26d55` to Platform `76e63499`/Builds `e66d782a`, staged in `49d7a9f7` after `2abe157d` retired the Story 16.3 transition).
  - `Directory.Build.targets` L76 requires EventStore **`5.7.1`** (not `5.4.0`), and `Directory.Build.targets` L5 / `eng/release_compatibility.py` L17 pin `FrontComposerPackageValidationBaselineVersion` / `PUBLISHED_BASELINE_VERSION` to **`6.2.0`** (not `5.0.0`).
- **Stale statements in Spine and companions:**
  - `ARCHITECTURE-SPINE.md` L147 & L688 still anchor their implementation notes to `"Implementation at 61dcd07f"` / `"At 61dcd07f"` (though the two specific facts they cite — CiCd depth-2 omission and v3 manifest / v1 release-handoff — remain true at `3534155e`).
  - `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` L133–140 still cites `61dcd07f` (EventStore `5.4.0`) and reports the November 21 dependency validation failure on `61dcd07f` / `a9e755da` (`"The committed graph therefore remains unqualified ... Its recovery still requires a specific Architecture and Release decision"`), contradicting live HEAD `3534155e` and `implementation-readiness.md` L24.
  - `_bmad-output/project-docs/architecture.md` L3, L362, L366, L369, L375 still cites `61dcd07f`, EventStore `5.4.0`, and `"Today the default package validation baseline is 5.0.0"`.
  - `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md` L36, `epics.md` L4227, and `epic-17-context.md` L54 note that `2abe157d` retired the Story 16.3 transition without noting that `49d7a9f7` subsequently staged an active transition currently present in `eng/dependency-graph-policy.json`.

---

### `CD-09` `[Medium]` — Spine Structural Seed omits `eng/publication_candidate.py`; Nonconformance Register has stale `053b2008` code claims and omits `ubuntu-24.04` runner drift

- **Spine Structural Seed omission (`ARCHITECTURE-SPINE.md` L1322–1335, L1389–1416):** Omits `eng/publication_candidate.py` (41.9 KB, implemented 2026-11-07 per `gov-1` L262–343) and `tests/eng/test_publication_candidate.py` (49 passing unit tests) from both the file tree and component diagram, even though `hexalith.publication-candidate.v1` is a central AD-19 artifact.
- **Stale `Code today` descriptions in `nonconformance-register-2026-09-08.md` (still anchored to `053b2008`, L3) vs. HEAD `3534155e`:**
  - `NC-1` (L14): cites `classify_release_payload(bind_live_fallback_digest=True)` — `bind_live_fallback_digest` no longer exists in `eng/release_evidence.py` (though legacy repo-var fallback still replaces AD-9 run-bound v3 authorization).
  - `NC-2` (L15): claims `vars.RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256` is `"never forwarded"` — it IS forwarded in `.github/workflows/release.yml:299` and read in `eng/release_prepublish.py:523` (though AD-9 now replaces repo-var fallback with `workflow_dispatch` `attestation-fallback-request`).
  - `NC-18` (L31): claims `select-ci` `"Selects one successful ci.yml push run only"` — `eng/release_contract.py` L231–305 (`select_release_prerequisites`) and `.github/workflows/release.yml` L67–69 already authenticate `.github/workflows/quality.yml` alongside `ci.yml`.
  - `NC-27` (L43): claims `"no CODEOWNERS"` — `.github/CODEOWNERS` now exists in the repository (though branch ruleset / `production` admin-bypass hardening remain open per `spec-g8-split-publisher-credential-contract.md` L67, L85).
- **Untracked runner-label nonconformance:** Spine AD-18 (L1111, L1117–1120) and Stack (L1380) mandate GitHub-hosted `ubuntu-24.04` as a Governance assertion, yet every checked-in workflow uses `runs-on: ubuntu-latest` (`.github/workflows/ci.yml:48`, `release.yml:22,178,223,334,404`, `release-publish.yml:21`, `release-evidence.yml:26`), with no explicit register row tracking the pin.

---

## Verified Companion Consistency Checks (Passing)

| Check Area | Evidence & Result |
| --- | --- |
| **9 governance-source LF SHA-256 & Git blob digests** | **PASS.** All 9 working-tree files (`prd.md`, `prd-addendum-2026-09-08.md`, `architecture.md`, `FC-DEP-1`, `g2-request`, `ARCHITECTURE-SPINE.md`, `nonconformance-register`, `gov-1`, `docs/release-trusted-publishing.md`) reproduce bit-for-bit against `spec-17-1` L576–584 (`Source digests after the 2026-11-29 readiness reconciliation`). |
| **AD-5 Policy Regression Example** | **PASS.** At `8199bcf7def7d9ddb39b1704429ba611d59fc08e`, `eng/dependency-graph-policy.json` raw Git blob SHA-256 is `ca0b7b7210c592d8431f8042ab350cd360ff255ccada6181804cffb3cdf5d43f` and AD-5 canonical JSON digest is `7a8cadff9a47a35c845fe7e65d3acd0f21d321dd5629f3e35ed565d656bdb023` — exact match with Spine L223. |
| **AD-13 Wire vs. Policy Golden Vectors** | **PASS.** All four digests at Spine L652–653 reproduce exactly: CI wire `f4a568e1...`, CI policy `5efc337a...`, Release wire `24dce1ed...`, Release policy `27503380...`. |
| **G-8 Evidence Storage vs. PRD §7** | **PASS.** Spine Deferred L1485–1528, L1604–1646, `prd.md` L588–590, `architecture.md` L367, L382–401, `epics.md` L4416, `gov-1` L192–202, and `SPEC.md` L50 all agree: CI retains raw packet/outputs/reports/sidecars, Git/owning spec retains coordinates/hashes/approval, and required live PR checks re-fetch and rehash the CI originals. |
| **AD-15 Disposition Precedence & Deferred Sentinel** | **PASS.** Spine AD-15 L715–760, L881–938, `architecture.md` L338–352, `prd.md` L489, `prd-addendum` L23, `epics.md` L4316–4323, L4516–4520, `epic-17-context.md` L46, and `SPEC.md` L47, L62 agree on Priority 1–6 ordering (including `publication_started=true` + zero external bytes + missing archive → `partial-publish-incident`) and `hexalith.release-verification-handoff-deferred.v1`. |
| **AD-18 Skipped Publisher (`review_state: "not-requested"`)** | **PASS.** Spine AD-15 L818–845, AD-18 L1147–1203, `architecture.md` L347–352, and `SPEC.md` L47, L62 agree on all three verified caller-skip shapes, `review_state: "not-requested"`, `approvers: []`, non-null `environment_protection`, and `incident: null`. |
| **2026-11-21 Finding #6 (Owner-Decision Register)** | **RESOLVED.** [November 29 specification](https://github.com/Hexalith/Hexalith.FrontComposer/blob/4f25290026aa93e7c73ef90184bce86bb794d7eb/_bmad-output/specs/spec-gov-1/SPEC.md) (L15–17, L54, L87–91) and `owner-decisions.md` (L4–16) are updated to the 2026-11-29 spine SHA-256 (`b26a74f5...`), 2026-11-19 NC-35 readbacks, 2026-11-17 tabletop, and 2026-11-29 runbook approval receipt. |

---

## Verified Brownfield Implementation Status Matrix (HEAD `3534155e`)

Read-only verification run on HEAD `3534155e`:
- `python3 eng/dependency_graph.py validate --commit 3534155e6721b5f8b8ae2f8f7527eddba150ca6b` → exit `0` (`ok: true`, `76` edges, `9` selectors validated).
- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_dependency_handoff.py tests/eng/test_release_disposition.py tests/eng/test_release_contract.py tests/eng/test_publication_candidate.py tests/eng/test_workflow_source_closure.py` → `135` tests ran, `OK` (`11.681s`).

| Governance Surface | Target Spine Contract | Actual Code at HEAD `3534155e` | Spine Accurately Marks Target vs. Implemented? |
| --- | --- | --- | --- |
| **AD-1 Graph depth-1/2** | Complete depth 1 + depth 2 for all root modules | `eng/dependency_graph.py:550` skips `github.com/hexalith/hexalith.cicd` depth-2 inventory | **Yes** (L147; stale SHA `61dcd07f`) |
| **AD-4/AD-8 Logical diff key** | 4-tuple `(depth, owner_repository, path, repository)` with fail-closed duplicate check | `eng/dependency_graph.py:861–865,950` uses 3-tuple with silent overwrite | **No** — untracked (`CD-06`) |
| **AD-9 Fallback fingerprints & v3 auth** | Committed blobs (no `sha256("missing")` sentinel); `workflow_dispatch` `attestation-fallback-request` + `hexalith.attestation-fallback-authorization.v3` | `eng/release_evidence.py:2322–2325` hashes working tree + `sha256("missing")`; repo-var fallback still in `release.yml:299` | **Yes** (NC-24; Structural Seed L1385–1387) |
| **AD-12 Policy fields & stages** | `release_owner_logins`, `attestation_capability`, `evaluator_authorizations.incident_recovery`, `post_release` `reusable: null` | Absent from `eng/dependency-graph-policy.json` & `eng/dependency_graph.py:2752–2762`; `post_release` has 7 rows naming `domain-release.yml`; `dependency_handoff.py:67,569` rejects `reusable: null` and `incident_recovery` | **Yes** (L420, L1357, NC-7, NC-8) |
| **AD-12a Consumer projection transition** | `consumer_projection_transition` with distinct `owner_commit` | Implemented in `eng/dependency_graph.py:785–860,2801–2815` & active in policy; allows same `owner_commit` if selectors/config differ | **Partial** (`CD-07`, `CD-08`) |
| **AD-13 CI handoff & wire caller** | `hexalith.dependency-release-handoff.v1`, 4-member wire caller, `select-ci` for `ci.yml` + `quality.yml`, no `--source-proof` authority | CI handoff v1 + 4-member wire caller (`dependency_handoff.py:21,55–108`) & `select-ci` (`release_contract.py:231–305`) **implemented**; `--source-proof` still accepted (`release_evidence.py:3281,4125`, `release_prepublish.py:402,545`); same-repo `release-publish.yml` prior-commit blob-match not yet implemented (`dependency_handoff.py:99–103`) | **Yes** (NC-11; register NC-18 stale per `CD-09`) |
| **AD-14/AD-17 Manifest schema** | `hexalith.release-evidence.v4` | `eng/release_evidence.py:70` emits `hexalith.release-evidence.v3` | **Yes** (L688, L1386, NC-25) |
| **AD-15 Release handoff, deferred sentinel, classifier, ledger, recovery** | Handoff v3, `hexalith.release-verification-handoff-deferred.v1`, Priority 1–6 classifier, `frontcomposer.release-ledger-record.v2`, `release-incident-preservation.yml` | Handoff v1 (`dependency_handoff.py:22`); 3-field `{ok,deferred,error}` sentinel (`release.yml:468–470`); 3-value `release_disposition.py:122`; ad-hoc `jq` ledger & no `post_release` auth (`release-evidence.yml:173,215–217,592–600`); `release-incident-preservation.yml` and `governance/release-ledger/` absent | **Yes** (L688, L715–716, L1386, NC-6/10/12/19/26/29/33) |
| **AD-18/AD-19 Split privilege boundary & runner** | Secretless `release.yml` builder + candidate-free `release-publish.yml` under `production`, `ubuntu-24.04`, `publication-candidate.v1` wired | `release.yml:225` (`prepare-candidate`) and `release-publish.yml:20–57` both execute candidate code under `production`; all workflows use `ubuntu-latest`; `eng/publication_candidate.py` exists locally (49 tests) but is unwired | **Mostly** (NC-32/34 accurate; `ubuntu-24.04` & `publication_candidate.py` omitted per `CD-09`) |
| **Deferred Conformance Gate** | `eng/validate_gov1_conformance.py`, `frontcomposer.gov1-split-conformance.v1`, `.github/CODEOWNERS`, no-bypass `main` ruleset | `eng/validate_gov1_conformance.py` absent; `.github/CODEOWNERS` present; ruleset/admin-bypass open | **Mostly** (register NC-27 stale on `CODEOWNERS` per `CD-09`) |
