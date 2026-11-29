# GOV-1 Architecture Update Review — Good-Spine Rubric (2026-11-29)

**Verdict:** `PASS-with-findings` · **Critical:** 0 · **High:** 0 · **Medium:** 2 · **Low:** 3

The 2026-11-29 update cleanly and completely closes `implementation-readiness.md` Findings 1–4 and 6 across both `ARCHITECTURE-SPINE.md` and `architecture.md`, preserves all 20 stable decision IDs (`AD-1`–`AD-19` + `AD-12a`), passes deterministic spine linting with zero findings, and passes independent cryptographic verification of all four AD-13 golden digests. No Critical or High contradictions remain. Two Medium drafting defects introduced in the amended AD-18 ledger text (`RW-01`, `RW-02`) and three Low consistency polish items (`RW-03`–`RW-05`) are recommended for quick autofix before freezing the spine digest.

## Reviewed Artifacts & Deterministic Checks

| Artifact / Check | Result |
| --- | --- |
| [ARCHITECTURE-SPINE.md](../ARCHITECTURE-SPINE.md) | 1,492 lines · raw SHA-256 `ad2dfa63a36a1a0a4f4aa9668f15266f511cb275feaa2f6f777b428b110f788b` · LF SHA-256 `fb12de193cb45e58c4f11febd0227a1447ed91b734a0aede200a6962390a1888` |
| [architecture.md](../../../architecture.md) | 511 lines · raw SHA-256 `0b4f0c8c935232fb2ce483f210fe68a866f5fb32fadc741f6e0c4269233b2830` · LF SHA-256 `644a56279e4a6b65a0811f287274b8bf24bdce1a60108a41a928b555ecd8ae15` |
| Repository baseline | `HEAD` `fc0bdb93e185bc72ba8b19fee5180085966f9c8e` |
| BMad spine lint (`lint_spine.py`) | **PASS** — `ok: true`, `total_findings: 0` |
| Decision ID continuity | **PASS** — all 20 IDs intact (`AD-1`–`AD-12`, `AD-12a`, `AD-13`–`AD-19`), zero renumbered/dropped, all carry `Binds`, `Prevents`, `Rule` |
| Local markdown links | **PASS** — 0 broken local links in both documents |
| AD-13 golden vectors (Python 3.14 AD-5 canonicalization) | **PASS** — all 4 SHA-256 digests independently recomputed and byte-matched (`f4a568e1…`, `5efc337a…`, `24dce1ed…`, `27503380…`) |

## Closure Verification — Findings 1–4 and 6

| Readiness Finding | Amended Rules | Companion Alignment (`architecture.md`) | Status |
| --- | --- | --- | --- |
| **F1 (High):** CI handoff `evaluator.caller` wire shape vs `eng/dependency_handoff.py` | AD-12 (L433–460), AD-13 (L609–635) | L270–273 | **Closed.** Explicitly separates 4-member wire `caller` (hashed into `definition_digest`, matching `eng/dependency_handoff.py` L55–108) from 3-member policy-lookup `caller` (hashed into `closure_digest`), defines same-repo `release-publish.yml` prior-reviewed `reusable.commit` lookup without breaking uniqueness (guaranteed by per-stage `caller.blob_sha256` uniqueness), and pins verified CI and Release golden vectors. |
| **F2 (High):** GOV-1 conformance equality map applying Release pins to CI handoffs | Deferred (L1357–1362, L1410–1457) | L383–386 | **Closed.** Stage-scoped equality map separates Shared candidate/policy bindings, CI stage (`evaluator_authorizations.ci`, explicitly exempt from Release `builds_commit`/`caller_blob_sha256`), Release stage (`evaluator_authorizations.release` bound to `builds_commit` and `caller_blob_sha256`), Verification stage (`post_release` + `gate-frozen` ledger + AD-18 `review_state: "not-requested"`), and Hostile-candidate stage, and mandates a positive fixture with differing CI and Release Builds pins. |
| **F3 (High):** AD-18 mandatory nonempty `approvers` vs skipped-publisher `gate-frozen` fixture | AD-15 (L830–834, L864–865), AD-18 (L1042–1082), Deferred (L1448–1449) | L345–350 | **Closed (with 2 Medium precision findings below).** Closed 4-value `review_state` (`"not-requested"`, `"approved"`, `"missing-approval"`, `"unexpected-approval"`) cleanly separates verified skipped-publisher runs (`approvers: []`, `incident: null`), approved runs entering `production` (nonempty `approvers` with ≥1 Release Owner), unauthorized runs (`"missing-approval"`), unexpected approvals (`"unexpected-approval"`), and unavailable API data (`actors.environment: null`). |
| **F4 (High):** Conflicting disposition precedence for `publication_started=true`, zero external bytes, missing archive | AD-15 (L693–694, L716–717, L729–730, L827–870, L919–922) | L339–345 | **Closed.** Disposition table, strict ordered precedence 1 → 6, incident-recovery trigger, and shared regression fixture now form one total, mutually exclusive, exhaustive mapping: Priority 1 unconditionally routes `publication_started=true` (even with zero external bytes and/or missing required archive) to `partial-publish-incident` with mandatory `incident_recovery` preservation. |
| **F6 (Medium):** Unspecified `release-verification-handoff.deferred.json` schema & AD-4/AD-8 self-reference diff key | AD-4 (L180–187), AD-8 (L289–305), AD-15 (L696–730), Consistency Conventions (L1228) | L213–216, L336 | **Closed.** Closed 8-member `hexalith.release-verification-handoff-deferred.v1` schema defines all literals, types, bounds, 4 API checks, and `missing-artifact` fail-closed path (subject to Priority 1). AD-4 proves logical key `(depth, owner_repository, path, repository)` uniqueness from AD-3 + single root owner; AD-8 adopts it, fails closed on duplicates, preserves the depth-1 `owner_commit` exception, forces FrontComposer root builds to materialize at the explicit candidate root commit (closing the historical self-ref checkout trap in `eng/dependency_graph.py`), and mandates depth-1-only and depth-2-only self-selector fixtures. |

## Findings

### Medium

#### RW-01 · Medium · AD-18 attaches the `environments/production` API nullability clause to `deployment_branch_policy` instead of `environment_protection`

- **Location:** [ARCHITECTURE-SPINE.md](../ARCHITECTURE-SPINE.md#L1033-L1042) vs [L1061-L1062](../ARCHITECTURE-SPINE.md#L1061-L1062), [L1075](../ARCHITECTURE-SPINE.md#L1075), and [AD-15 L831](../ARCHITECTURE-SPINE.md#L831).
- **Issue:** AD-18 lines 1039–1042 read: *"and `deployment_branch_policy` is exactly `{protected_branches, custom_branch_policies, branches}` with booleans and an ordinally sorted unique string array containing `main` (or JSON `null` strictly when the `environments/production` API is unavailable or malformed)."* Syntactically, that parenthetical attaches JSON `null` to the nested `deployment_branch_policy` member rather than the top-level `environment_protection` object. When `environments/production` is unavailable or malformed, none of `environment_protection`'s six fields can be populated, and AD-15 line 831 plus AD-18 lines 1061 and 1075 explicitly expect `environment_protection: null`. Conversely, if the API succeeds on an unprotected environment returning `deployment_branch_policy: null`, the phrasing muddies whether the whole object or only the sub-field becomes `null`.
- **Action (autofix):** Mirror the `actors` pattern on lines 1042–1046: state at line 1033 that *"`environment_protection` is JSON `null` strictly when the `environments/production` API is unavailable or malformed; otherwise it is exactly `{name, observed_at, required_reviewers, prevent_self_review, can_admins_bypass, deployment_branch_policy}`..."* and remove the trailing parenthetical from `deployment_branch_policy`.

#### RW-02 · Medium · AD-18 failure-disposition clause carves out only AD-15 Priority 1, creating a precedence ambiguity with Priorities 2–3

- **Location:** [ARCHITECTURE-SPINE.md](../ARCHITECTURE-SPINE.md#L1074-L1078) vs [AD-15 L828-L831](../ARCHITECTURE-SPINE.md#L828-L831), [L838-L866](../ARCHITECTURE-SPINE.md#L838-L866).
- **Issue:** AD-18 lines 1074–1078 state: *"Any `actors: null`, `actors.environment: null`, `environment_protection: null`, `review_state: "missing-approval"`, or `review_state: "unexpected-approval"` fails closed as `non-compliant` (or `partial-publish-incident` when AD-15 Priority 1 applies) and never satisfies `gate-frozen`, `no-releasable-commits`, `rejected-before-publication`, or `compliant-candidate`."* Under AD-15's total 1 → 6 precedence, Priorities 2 (`deferred-no-ci-handoff`) and 3 (`missing-artifact`) are evaluated *before* Priority 5 (`non-compliant`). If an attempt is already missing a required artifact (Priority 3) or carries a valid deferred sentinel (Priority 2) and simultaneously hits a `/approvals` or `environments/production` API outage (`actors.environment: null`) or an anomalous `review_state: "unexpected-approval"`, one implementer following AD-15's strict 1 → 6 order emits `missing-artifact` / `deferred-no-ci-handoff`, while another following AD-18's Priority-1-only carve-out overrides to `non-compliant`. Both are terminal incident states, but ledger disposition determinism requires one outcome.
- **Action (autofix):** Align AD-18 line 1076 to *"fails closed as `non-compliant` (unless a higher-precedence AD-15 Priority 1–3 incident disposition applies)"*—or, if `review_state: "unexpected-approval"` should disqualify `deferred-no-ci-handoff`, state that explicitly in AD-15 Priority 2 (L724–725 and L828/L853).

### Low

#### RW-03 · Low · Inline `missing-artifact` clauses in AD-15 lines 751–752 and 782 omit the Priority 1 caveat

- **Location:** [ARCHITECTURE-SPINE.md](../ARCHITECTURE-SPINE.md#L751-L752), [L782](../ARCHITECTURE-SPINE.md#L782) vs [L693-L694](../ARCHITECTURE-SPINE.md#L693-L694), [L729-L730](../ARCHITECTURE-SPINE.md#L729-L730), [L838-L850](../ARCHITECTURE-SPINE.md#L838-L850).
- **Issue:** Lines 693–694 and 729–730 explicitly add *"(unless Priority 1 `partial-publish-incident` applies)"*, whereas lines 751–752 (`publication_candidate` null/non-null mismatch) and 782 (role/topology disagreement) state `missing-artifact` without that parenthetical. Priority 1 at lines 838–850 already overrides unconditionally, so enforceability holds, but repeating the qualifier makes all four inline AD-15 rules uniform.
- **Action (autofix):** Append *"(unless Priority 1 `partial-publish-incident` applies)"* to lines 752 and 782.

#### RW-04 · Low · AD-13 line 627–628 phrasing ("binds both into AD-17") overstates direct membership of CI `evaluator.definition_digest` in AD-17

- **Location:** [ARCHITECTURE-SPINE.md](../ARCHITECTURE-SPINE.md#L627-L628) vs [AD-17 L988-L994](../ARCHITECTURE-SPINE.md#L988-L994).
- **Issue:** Pre-existing sentence carried over into the amended AD-13 wire-evaluator block: *"Release recomputes `definition_digest` and the raw handoff SHA-256 and binds both into AD-17."* AD-17 closes `workflow_provenance.ci` to `{run, evidence_sha256}` (transitively binding CI `evaluator.definition_digest` through `evidence_sha256`) and defines a separate `workflow_provenance.definition_digest` over `{ci, release}`.
- **Action (autofix):** Clarify line 627–628 to *"Release recomputes and verifies `evaluator.definition_digest` plus the raw handoff SHA-256, binding the raw handoff SHA-256 (which transitively seals the CI evaluator closure) into AD-17."*

#### RW-05 · Low · Pre-existing missing `[ADOPTED]` tag on AD-18 heading

- **Location:** [ARCHITECTURE-SPINE.md](../ARCHITECTURE-SPINE.md#L1001).
- **Issue:** `### AD-18 — publication actor and least-privilege stage tokens` is the only heading among the 20 decisions that omits `[ADOPTED]`. Pre-existing, cosmetic only.
- **Action (ignore or minor polish):** Add `` `[ADOPTED]` `` if touching AD-18 for RW-01/RW-02.

## Good-Spine Rubric Summary

| Rubric Dimension | Assessment |
| --- | --- |
| Fixes target divergence points without regressions | **Pass** — all 5 target readiness findings (1–4, 6) are closed with deterministic rules, closed schemas, and pinned fixtures. |
| Every amended AD Rule is enforceable and prevents its stated divergence | **Pass with 2 Medium refinements** — AD-4, AD-8, AD-12, AD-13, AD-15, and Deferred are fully enforceable; AD-18 needs the `RW-01`/`RW-02` wording tightenings so two ledger producers cannot diverge on API failure or Priority 2–3 overlap. |
| Mutual consistency (`ARCHITECTURE-SPINE.md` ↔ `architecture.md`) | **Pass** — every amended point in `architecture.md` (L5, L213–216, L270–273, L336–350, L383–386) accurately projects the spine without contradicting any closed schema or trust rule. |
| Cross-AD internal consistency | **Pass with minor caveats** — AD-4/AD-8 and Deferred have zero contradictions; AD-12/AD-13/AD-15/AD-17 have only Low wording polish (`RW-03`, `RW-04`); AD-15/AD-18 has `RW-01` and `RW-02`. |
| Brownfield ratification & operational envelope | **Pass** — `eng/dependency_handoff.py` wire/lookup split is now ratified by AD-12/AD-13; `eng/dependency_graph.py` root-commit materialization gap is preemptively closed by AD-8; G-8 target-vs-brownfield deltas remain transparently disclosed. |
