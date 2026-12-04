# Adversarial Divergence Review — GOV-1 Architecture Spine & Parent Projection (2026-11-29 Update Pass)

- **Reviewer lens:** Adversarial Divergence Reviewer (*construct two units one level down that each obey every AD to the letter yet still build incompatibly — clashing shared-data shapes, two owners of one entity, conflicting state-mutation paths*)
- **Date:** 2026-11-29
- **Targets reviewed (read-only):**
  - `_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md` (updated `2026-11-29`)
  - `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` (updated `2026-11-29`)
- **Cross-checked against repo baseline (read-only):** `eng/dependency_handoff.py`, `eng/dependency_graph.py`, `eng/workflow_source_closure.py`, `.github/workflows/release.yml`, `.github/workflows/release-publish.yml`
- **Verdict:** **FAIL**
- **Finding counts:** `0 Critical`, `4 High`, `2 Medium`, `1 Low`

---

## Executive Summary

The 2026-11-29 amendments substantially tighten the spine in all five targeted areas:
- The AD-12/AD-13 4-member wire `caller` vs. 3-member policy-lookup `caller` split is clear, and all four AD-13 golden-vector SHA-256 digests (`f4a568e1…`, `5efc337a…`, `24dce1ed…`, `27503380…`) verify identically under Python 3 AD-5 canonicalization.
- The AD-4/AD-8 logical diff key `(depth, owner_repository, path, repository)` plus explicit candidate-root materialization is mathematically sound under AD-3 intra-`.gitmodules` uniqueness.
- The Deferred GOV-1 conformance equality map cleanly unblocks valid packets whose active-policy CI and Release Builds pins differ.

However, adversarial pair construction still breaks the 2026-11-29 text in **4 High**, **2 Medium**, and **1 Low** places where two conforming downstream units obey every AD literally yet produce incompatible closed JSON envelopes, contradictory dispositions, or conflicting `incident_recovery` triggers. Closing the 4 High findings is required before passing the gate.

---

## Findings

### ADV-1 — `[HIGH]` AD-18 failure rule collides with AD-15 Priority 2/3, and active-policy activation is undefined for `post_release` and `incident_recovery`

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-12 (L421–L423), AD-13 (L638–L641), AD-15 (L721–L730, L798–L800, L828–L831, L851–L862), AD-18 (L1044–L1078)
  - `architecture.md`: L336–L350

#### Adversarial Pair 1A — Precedence collision on `deferred-no-ci-handoff` and `missing-artifact`
Construct a Release run with `publication_started == false`, zero external bytes, skipped/unstarted publisher, and **either** (i) a valid `release-verification-handoff.deferred.json` (AD-15 Priority 2) **or** (ii) a missing/corrupt Release handoff archive (AD-15 Priority 3), **while simultaneously** `GET /actions/runs/<run_id>/approvals` or `environments/production` returns HTTP 503 (`actors.environment: null`, `environment_protection: null`) or returns an unexpected approval (`review_state: "unexpected-approval"`).

- **Unit A (implements AD-15 Priority 1 → 6 literally, L838–L862):** Evaluates Priority 1 (false), then Priority 2 (`deferred-no-ci-handoff`, whose four checks in L721–L726 never require non-null `actors.environment` or `environment_protection`) or Priority 3 (`missing-artifact`), and emits **`deferred-no-ci-handoff`** or **`missing-artifact`**. It never reaches Priority 5 (`non-compliant`).
- **Unit B (implements AD-18 L1074–L1078 literally):** Reads *"Any `actors: null`, `actors.environment: null`, `environment_protection: null`, `review_state: "missing-approval"`, or `review_state: "unexpected-approval"` fails closed as `non-compliant` (or `partial-publish-incident` when AD-15 Priority 1 applies)"* — noting AD-18 explicitly carved out **only** AD-15 Priority 1, not Priority 2 or 3 — and emits **`non-compliant`**.

#### Adversarial Pair 1B — Missing active-policy source for `post_release` and `incident_recovery`
AD-12 **Activation** (L421–L423) defines the active policy commit **only** for PR (`event_base`), push (`github.event.before`), and Release (`ci_handoff.dependency_policy.commit`). It never defines which commit supplies the active policy for `post_release` (`workflow_run`) or `incident_recovery` (`workflow_dispatch`).

Construct either:
1. A `deferred-no-ci-handoff`, `missing-artifact`, or Priority 1 `partial-publish-incident` run where **`ci_handoff` does not exist** (yet `post_release` must authenticate its own `evaluator_authorizations.post_release` closure before any ledger decision per AD-15 L799–L800 and must consult `release_owner_logins` to classify `actors.environment.review_state` per AD-18 L1064–L1070); **or**
2. Historical re-verification or incident recovery of an older Release after the `post_release` or `incident_recovery` action pin advanced on `main` (explicitly allowed by AD-13 L638–L641).

- **Unit A (implements AD-15 L798–L800 literally):** Reloads policy exclusively from `ci_handoff.dependency_policy.commit` (`revisions.base`) to authenticate `post_release` and read `release_owner_logins`. It **cannot emit** a `deferred-no-ci-handoff` or `missing-artifact` ledger record (no `ci_handoff` exists) and **rejects** any upgraded `post_release` / `incident_recovery` pin on historical runs.
- **Unit B (implements AD-13 L638–L641):** Loads the current `main` prior-base policy (`verification_run.head_sha^1` / `recovery_run.head_sha^1`) to authorize `post_release` / `incident_recovery` closures (and to read `release_owner_logins` when `ci_handoff` is absent), while using `ci_handoff.dependency_policy.commit` strictly for historical Release verification.

#### Required Tightening
1. In **AD-18 (L1074–L1078)**, explicitly state whether AD-15 Priority 2 (`deferred-no-ci-handoff`) and Priority 3 (`missing-artifact`) preempt AD-18 `non-compliant` failures (mirroring Priority 1), OR add `actors.environment.review_state == "not-requested"` and non-null `environment_protection` as explicit requirements inside AD-15 Priority 2 (L721–L726 & L828) so both sections yield the identical ordering.
2. In **AD-12 Activation (L421–L424)**, explicitly define the active-policy commit for `post_release` and `incident_recovery` (e.g., first-parent commit of the verifier/recovery workflow's `main` head for authorizing `post_release`/`incident_recovery` closures and for fallback `release_owner_logins` when no `ci_handoff` exists; `ci_handoff.dependency_policy.commit` exclusively for validating the Release's CI/Release closures, dependency graph, and `release_owner_logins` when `ci_handoff` is present).

---

### ADV-2 — `[HIGH]` AD-15 Priority 1 → 6, attempt-classifier prose, and `gate-frozen` / `rejected-before-publication` rules yield conflicting dispositions and `incident_recovery` triggers on three concrete tuples

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-15 (L747–L768, L783–L794, L825–L871, L918–L922)
  - `architecture.md`: L336–L350

#### Tuple 2A — Failed/cancelled publisher + `publication_started == false` + inconclusive external API inspection (503/timeout)
- **Unit A (follows AD-15 Priority 1 L841–L844 & table L827 literally):** Reads `"(or external inspection is inconclusive after publication_started == true)"`. Because `publication_started == false`, Priority 1 does not match; Unit A falls through to Priority 5 **`non-compliant`** and does **not** trigger `incident_recovery`.
- **Unit B (follows Attempt Classifier L788–L793 literally):** Reads *"a failed/cancelled publisher may report `publication_started` false **only when external API inspection confirms that no package/Release mutation occurred** ... any mismatch between authenticated job state, the owner-controlled marker, and these fields, is `partial-publish-incident`."* Because external inspection was inconclusive and did not confirm non-mutation, Unit B fires Priority 1 **`partial-publish-incident`** and **requires `incident_recovery`**.

#### Tuple 2B — Gate-frozen (`publish_gate_variable == "false"`) + `build-publication-candidate` FAILED (`failure`) + `publish-publication-candidate` `skipped` + `publication_started == false` + zero external bytes
- **Emitter divergence:**
  - **Emitter A** sees `builder == "failure"` and writes `prepublication_denial: "builder-failed"` (following L767: agrees with authenticated job results).
  - **Emitter B** sees `publish_gate_variable != "true"` (so Priority 4 cannot match, L764 says `prepublication_denial` is `null` except for `rejected-before-publication`, and `gate-frozen` L832 requires `prepublication_denial: null` *"regardless of whether the builder ran"*) and writes `prepublication_denial: null`.
- **Verifier divergence:**
  - On Emitter A's payload (`"builder-failed"`), Priority 4 requires `publish_gate_variable == "true"`, so every verifier falls through to Priority 5 **`non-compliant`** (incident).
  - On Emitter B's payload (`null`), **Verifier A** matches Priority 6 **`gate-frozen`** (`incident: null`) via L832 (*"regardless of whether the builder ran"*), silently masking a broken build as clean `gate-frozen`; **Verifier B** treats `builder == "failure"` / `release_run.conclusion == "failure"` as a reached-phase failure at Priority 5 **`non-compliant`** (`incident: {kind: "non-compliant", phase: "builder"}`).

#### Tuple 2C — `publish_gate_variable == "false"` (or `release_plan == null`), YET `publish-publication-candidate` RAN (concluded `failure` or `success`) with `publication_started == false`, `published == false`, zero external bytes
- **Unit A (follows L789–L793 literally):** *"With any non-`true` gate value the publisher must be skipped, both booleans are false... any mismatch between authenticated job state, the owner-controlled marker, and these fields, is `partial-publish-incident`."* Classifies **`partial-publish-incident`** and requires **`incident_recovery`**.
- **Unit B (follows Priority 1 L841–L845 literally):** Priority 1 checks disagreement only among `(publisher job state, publication_started, published, external state)` (not `publish_gate_variable` or `release_plan == null`). For `(gate="false", publisher="failure", publication_started=false, published=false, external=none)` or `(release_plan=null, publisher="success", publication_started=false, published=false, external=none)` (note L787 says *"a successful publisher **with a release plan** requires both true"*), Unit B skips Priority 1 and classifies **`non-compliant`** (Priority 5, no `incident_recovery`).
- **Unit C (for `release_plan == null` only, follows L750–L752 literally):** Reads *"if the publisher starts, the descriptor must additionally carry a non-null release plan. A null value after builder success... is `missing-artifact`"* and classifies **`missing-artifact`** (Priority 3, no `incident_recovery`).

#### Required Tightening
1. In AD-15 Priority 1 (L827 & L842–L843), widen the inconclusive-external clause to *"inconclusive after `publication_started == true` OR after any non-`skipped` publisher job"* so Priority 1 and L788–L789 agree.
2. Specify one exact rule for `(publish_gate_variable != "true", builder="failure", publisher="skipped")`: tighten `gate-frozen` (L832) to `builder in {success, skipped}` and specify that a failed builder under a non-`true` gate emits `prepublication_denial: null` and classifies as Priority 5 `non-compliant` (or explicitly allow `prepublication_denial: "builder-failed"` under Priority 4 regardless of gate value).
3. Replace Priority 1's prose *"publisher/marker/external state disagrees"* with a closed boolean predicate over `(publisher_conclusion, publish_gate_variable, release_plan_present, publication_started, published, external_evidence)` so every non-skipped publisher violation maps deterministically to exactly one of Priority 1 (`partial-publish-incident` + `incident_recovery`) or Priority 5 (`non-compliant`, no `incident_recovery`).

---

### ADV-3 — `[HIGH]` Deferred GOV-1 conformance packet (`frontcomposer.gov1-split-conformance.v1`) has an unclosed `verification.release_run` shape, omits the artifact projection for `verification`'s ledger record, and leaves `publish_gate_variable` type and `checks` scoping ambiguous

- **References:**
  - `ARCHITECTURE-SPINE.md`: Deferred (L1352–L1458); AD-15 (L714–L715, L755, L815, L830–L834)

While the stage-scoped CI vs. Release Builds pin rules (L1421–L1440) work cleanly when CI and Release pins differ, four schema/validator divergences remain:

1. **Clashing closed-schema shapes for `evidence_runs.verification.release_run`:**
   - L1369 defines *"A run projection used below is exactly `{repository, workflow_path, run_id, run_attempt, job_name, head_sha, event, conclusion}`"* (8 members).
   - L1404 describes `verification` as `{run, release_run, disposition, incident}` with *"the identical gate-frozen Release coordinates"*.
   - L1444–L1445 states `verification.release_run` *"equals the authenticated `gate_frozen_release.run` coordinates (`repository, workflow_path, run_id, run_attempt`)"* (4 members).
   - AD-15 L816 defines ledger `release_run` as 5 members `{repository, workflow_path, run_id, run_attempt, conclusion}`.
   - Under closed AD-5 schemas, **Validator A** (expecting 8 members), **Validator B** (expecting 4 members), and **Validator C** (expecting 5 members) reject each other's packets.
2. **No artifact projection to fetch and authenticate `evidence_runs.verification`'s ledger record:**
   - L1445–L1449 require the validator to verify `verification`'s `evaluator` (against `evaluator_authorizations.post_release`) and its ledger record (`candidate == frontcomposer_commit`, `disposition: "gate-frozen"`, `incident: null`, `actors.environment` with `review_state: "not-requested"`, `approvers: []`).
   - Unlike `ci` (`{run, handoff_artifact}`) and `gate_frozen_release` (`{run, handoff_artifact, ...}`), `verification` is closed to `{run, release_run, disposition, incident}` with **no `ledger_artifact` projection**, and AD-15 defines no run-bound artifact or member name for the verification ledger record.
   - **Validator A** guesses an Actions artifact name on `verification.run`; **Validator B** looks for a `checks` entry carrying the ledger record; **Validator C** reads the repository-tracked REL-AI-1 ledger (which is not yet committed at `frontcomposer_commit`). They cannot interoperate.
3. **`publish_gate_variable` JSON type clash (`string | null` vs. `boolean`):**
   - AD-15 L714–L715 explicitly types `publish_gate_variable` in `deferred.json` as `(nonempty string, or JSON null when unset)`.
   - AD-15 handoff v3 (L755), ledger v2 (L815), disposition table (L830–L834), and Deferred `gate_frozen_release` (L1402: *"with successful run, literal `false`, `skipped`, false, false, and empty array"*) omit quotes and omit the `string | null` type constraint.
   - **Unit A** serializes `"false"` (string, matching GitHub `vars.*` and L714–L715); **Unit B** serializes `false` (JSON boolean, reading L1402 alongside adjacent boolean literals `false, false`). Both fail each other's strict type validation and produce different AD-5 digests.
4. **`checks` scoping for hostile-candidate and `"non-review"` rows (L1412–L1419):**
   - L1412 exempts *"non-review/non-hostile check producer head"* from `== frontcomposer_commit` without binding the hostile check's `producer.head_sha` to `evidence_runs.hostile_candidate.run.head_sha` (and `"non-review"` contradicts L1413 requiring every reviewer producer head to equal `frontcomposer_commit`).
   - L1418–L1419 (*"Checked outputs that emit candidate or policy projections name `frontcomposer_commit`..."*) fail to exempt the hostile-candidate check output, whose candidate is `hostile_candidate.run.head_sha` (with `base_commit == frontcomposer_commit`). **Validator A** rejects a valid hostile-candidate output naming the hostile commit; **Validator B** exempts it.
   - *(Minor)* In L1439–L1440, *"every `github.com/hexalith/hexalith.builds` implementation-action pin in `evaluator.actions` equals `builds_commit`"* is vacuously true if `evaluator.actions` contains zero Builds actions; require count `>= 1`.

#### Required Tightening
1. Pin `evidence_runs.verification.release_run` to an exact closed member set (`{repository, workflow_path, run_id, run_attempt}`).
2. Add `ledger_artifact` (closed artifact projection) to `evidence_runs.verification`, and pin the `release-evidence.yml` run-bound artifact name and member path in AD-15 (e.g., `release-ledger-record-<run_id>-<run_attempt>` / `release-ledger-record.json`).
3. Explicitly specify across AD-15 (handoff v3, ledger v2, disposition table) and Deferred `gate_frozen_release` that `publish_gate_variable` is ALWAYS JSON `string` (nonempty, e.g. `"true"` / `"false"`) or JSON `null` when unset — never a JSON boolean.
4. Bind hostile check rows in `checks` explicitly to `producer.head_sha == evidence_runs.hostile_candidate.run.head_sha` (and output `base_commit == frontcomposer_commit`), remove the ambiguous `"non-review/"` qualifier, and require at least one `github.com/hexalith/hexalith.builds` action in `gate_frozen_release`'s `evaluator.actions`.

---

### ADV-4 — `[HIGH]` AD-18 `environment_protection` compliance checks and unscoped multi-attempt `/approvals` history allow incompatible ledger JSON and conflicting dispositions

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-18 (L1012–L1014, L1033–L1083); AD-9 (L348–L376); AD-15 (L825–L835)

#### Adversarial Pair 4A — Multi-attempt `GET /actions/runs/<run_id>/approvals` leakage
GitHub's `GET /actions/runs/<run_id>/approvals` endpoint is keyed by `run_id` only, not `(run_id, run_attempt)` (a constraint AD-9 already mitigates on L351 & L375 via attempt-bound comments). Yet AD-18 L1052–L1053 defines `approvers` as *"all GitHub review-history `approved` records naming `production`"* with no attempt boundary.

Construct a re-run (`run_attempt: 2`) of a `run_id` whose Attempt 1 entered `production`, was approved by Release Owner `alice`, and failed before publication:
- If Attempt 2 runs after setting `HEXALITH_RELEASE_PUBLISH_ENABLED="false"` (publisher `skipped`, should be `gate-frozen`), **Unit A** (literal AD-18 L1052–L1053) reads Attempt 1's `alice` approval from `/approvals`, emits `approvers: ["alice"]` + `review_state: "unexpected-approval"`, and fails closed as **`non-compliant`**.
- Conversely, if Attempt 2 re-enters `production` without a fresh Release Owner approval (e.g., admin bypass), **Unit A** accepts Attempt 1's `alice` row and emits `review_state: "approved"`, whereas **Unit B** (enforcing per-attempt approval freshness consistent with AD-9) rejects Attempt 1's row on Attempt 2.

#### Adversarial Pair 4B — `environment_protection` policy violations & `deployment_branch_policy` shape on 200 OK responses
1. Suppose `GET /environments/production` succeeds (200 OK) and returns `can_admins_bypass: true` (the repository's actual 2026-11-19 state) during a `gate-frozen` run (`publisher: skipped`, `approvers: []`, `review_state: "not-requested"`).
   - **Unit A** enforces only AD-18 L1074–L1077 (`actors: null`, `actors.environment: null`, `environment_protection: null`, `missing-approval`, `unexpected-approval`) -> sees non-null `environment_protection` and `review_state: "not-requested"`, and classifies **`gate-frozen`** (`incident: null`).
   - **Unit B** enforces AD-18 L1013–L1014 (*"requires Release Owner review, allows deployments from `main` only, and grants no admin bypass"*) + AD-15 Priority 5 (*"any ... AD-18 actor/environment check fails"*) -> classifies **`non-compliant`**!
2. AD-18 L1039–L1041 attach `(or JSON null strictly when the environments/production API is unavailable or malformed)` directly after `deployment_branch_policy` (whose schema requires `branches` to contain `"main"`).
   - In GitHub's REST API, when `protected_branches: true` and `custom_branch_policies: false`, no custom branch policies exist (`branches` is `[]`, not `["main"]`), and when no branch policy is configured, GitHub returns `deployment_branch_policy: null` on a valid 200 OK response.
   - **Unit A** applies the parenthetical to `environment_protection` as a whole (matching L1075) and treats `branches: []` or `deployment_branch_policy: null` as a malformed API response (`environment_protection: null`, `actors.environment: null` -> `non-compliant`).
   - **Unit B** applies the parenthetical to `deployment_branch_policy` inside a non-null `environment_protection` (or synthesizes `["main"]` for `protected_branches: true`), emitting incompatible ledger JSON.

#### Required Tightening
1. Explicitly state whether `environment_protection` policy invariants (`can_admins_bypass == false`, non-empty `required_reviewers`, `prevent_self_review == true` when `len(release_owner_logins) >= 2`, `main`-only branch restriction) fail closed as `non-compliant` on **every** disposition (including `gate-frozen` / `no-releasable-commits`) or **only** when the protected publisher runs, and enumerate those predicates explicitly in AD-18 L1074–L1078.
2. Separate `environment_protection: null` (strictly API unavailable/malformed) from `deployment_branch_policy: null` (valid 200 OK response with no branch restriction configured, which fails the `main`-only policy check), and define `branches` cleanly for both GitHub modes (`[]` when `protected_branches == true and custom_branch_policies == false`; sorted non-empty array containing `"main"` when `custom_branch_policies == true`).
3. Close the multi-attempt `/approvals` ambiguity: either forbid governed publication on `run_attempt > 1` (requiring a fresh `workflow_dispatch` so `/actions/runs/{run_id}/approvals` is 1:1 with `run_attempt == 1`), or specify deterministic attempt-handling rules for `approvers` and `review_state`.

---

### ADV-5 — `[MEDIUM]` AD-15 `release-verification-handoff.deferred.json` permits a `candidate: null` loophole and leaves `job_results` caller-blob authority undefined on off-`main` dispatches

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-15 (L696–L730, L811–L823); AD-13 (L577–L579)
  - `.github/workflows/release.yml`: L47–L81

1. **`candidate: null` loophole and ledger divergence:**
   - AD-13 dispatches `release.yml` using `github.sha` (there is no `commit` input), yet AD-15 L711 allows `candidate: null` *"when the dispatched commit input was absent or failed 40-hex validation"* and verifier check (2) (L723) checks only *"every `release_run` and **non-null** `candidate` coordinate matches the authenticated Release run"*.
   - When `verify-source` fails at `select-ci` on a valid 40-hex `github.sha`, **Emitter A** reads `github.sha` and emits `"candidate": "<40-hex>"`, while **Emitter B** reads `needs.verify-source.outputs.candidate` (empty on failure, matching current `release.yml` L81) and emits `"candidate": null`. Both pass check (2), and then **Verifier 1** copies `sentinel.candidate` (`null`) into `ledger.candidate` while **Verifier 2** populates `ledger.candidate` from Release API `head_sha` (`<40-hex>`).
2. **Untrusted `job_results` caller blob on off-`main` / unauthorized dispatches:**
   - L707 defines `job_results` as *"the closed direct-needs map from the caller blob"*. When `release.yml` is dispatched on a non-`main` branch (failing `DISPATCH_REF != refs/heads/main`) and emits `deferred.json`, there is no authenticated CI handoff or active policy authorizing that branch's `release.yml`. **Verifier A** reads `needs:` from the untrusted `head_sha:.github/workflows/release.yml`; **Verifier B** validates against the active-policy-authorized `release.yml` on `main` and rejects the sentinel as `missing-artifact`.

#### Required Tightening
1. Require `sentinel.candidate` to equal the authenticated Release API `head_sha` whenever `head_sha` is a valid non-zero lowercase 40-hex SHA; reject `sentinel.candidate == null` when API `head_sha` is valid 40-hex, and pin `ledger.candidate` to that exact value.
2. For `deferred.json`, authenticate `job_results` keys and conclusions directly against the GitHub Actions Jobs API (and against the active-policy-authorized `release.yml` topology when dispatched on `refs/heads/main`), never against an unauthenticated branch's workflow blob.

---

### ADV-6 — `[MEDIUM]` AD-12 same-repository `release` policy row pre-authorization (`row.reusable.commit` + stage-unique `caller.blob_sha256`) creates PR-gate lookup divergence

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-12 (L433–L468); AD-13 (L609–L636)

- AD-12 L437–L439 drops `commit` from `row.caller` *"so a future local workflow blob can be approved before its commit exists"* and L463–L465 permits locating `caller.blob_sha256` at either `candidate:caller.workflow_path` or `tests/ci-governance/fixtures/`.
- For FrontComposer's same-repository `release` call (`release-publish.yml`), however, AD-12 L454–L460 retains `row.reusable.commit` (*"an earlier reviewed `row.reusable.commit`"*), while the PR gate (L461–L466) defines no fixture fallback for `row.reusable` and does not specify whether `row.reusable.commit` must be a merged ancestor of `event_base` vs. any local Git commit object.
  - **PR-Gate Unit A** resolves `row.reusable` strictly from `row.reusable.commit:.github/workflows/release-publish.yml` and enforces `merge-base --is-ancestor row.reusable.commit event_base` (which prevents pre-authorizing a new `release-publish.yml` in a policy-only PR before landing an un-releasable `release-publish.yml` on `main`).
  - **PR-Gate Unit B** accepts unmerged commits or fixture blobs for `row.reusable` to support pre-authorization without landing unauthorized workflow bytes first.
- Additionally, because `caller.blob_sha256` is unique within `evaluator_authorizations.release` (L437) and `release.yml` references `.github/workflows/release-publish.yml` with no commit SHA, a policy cannot simultaneously authorize an old and new `release-publish.yml` when `release.yml` itself is unchanged.
- *(Note on code reference wording)*: AD-13 L610 and `architecture.md` L272 state *"matching `eng/dependency_handoff.py`"*. In the checked-in brownfield code, `eng/dependency_handoff.py` currently matches the 4-member wire `caller` + `definition_digest` shape, but rejects `reusable: null` (L67), omits `incident_recovery` (L569), and checks `row == projection` (L103) without same-repo `reusable.commit` projection. Phrase this as *"matching `eng/dependency_handoff.py`'s wire `caller`/`definition_digest` contract (extended under G-8 for `reusable: null`, `incident_recovery`, and same-repository `release` lookup)"* so implementers do not assume `eng/dependency_handoff.py` already supports those cases.

#### Required Tightening
1. Explicitly specify the PR-gate resolution rule for `row.reusable` in same-repository `release` rows (either require `row.reusable.commit` to be an ancestor of `event_base` with no fixture fallback and document the staging sequence, or drop `commit` from same-repository `row.reusable` with fixture lookup matching `row.caller`).
2. Key `evaluator_authorizations.release` uniqueness by `(caller.blob_sha256, reusable.blob_sha256)` (or explicitly document that `release-publish.yml`-only transitions replace the single row in a policy-only commit).

---

### ADV-7 — `[LOW]` AD-8 diff-evidence `changes[*].key` JSON member set and `added` depth-1 subsumption nuance

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-4 (L180–L190), AD-8 (L289–L305)
  - `eng/dependency_graph.py`: L861–L887, L948–L980

- The AD-4/AD-8 logical diff key `(depth, owner_repository, path, repository)` and explicit root materialization at candidate root commit are **mathematically sound**: AD-3's per-`.gitmodules` uniqueness of both normalized identities and paths guarantees zero collisions at depth 1, depth 2, and across depths under root self-references.
- Two minor diagnostic-format ambiguities remain (neither changes the deduplicated `affected_modules` set):
  1. AD-8 specifies the 4-tuple key but does not pin the serialized JSON object shape of `changes[*].key` (`{depth, owner_repository, path, repository}` vs. the 3-member object currently emitted at `eng/dependency_graph.py` L950).
  2. AD-8 L297–L298 specifies that a **`changed`/`removed`** depth-1 edge subsumes depth-2 changes owned by its prior/candidate module, whereas `eng/dependency_graph.py` L974–L978 also record `subsumed_by` for **`added`** depth-1 edges (which changes `changes[*].subsumed_by` when a module simultaneously moves paths via a depth-1 `removed` + `added` pair).

#### Required Tightening
Pin `changes[*].key` to `{depth, owner_repository, path, repository}` and align `subsumed_by` handling for `added` depth-1 edges.

---

## Verification Matrix (5 Requested Attack Surfaces)

| Surface | Status | Findings |
| --- | --- | --- |
| 1. AD-12/13/15/17/19 evaluator wire vs. policy-lookup projection (incl. golden vectors) | Golden vectors verified; 2 holes found | ADV-1 (Pair 1B), ADV-6 |
| 2. Deferred GOV-1 conformance equality map (`frontcomposer.gov1-split-conformance.v1`) | Stage-scoped CI/Release pins clean; 4 schema/validator holes found | ADV-3 |
| 3. AD-18 vs. AD-15 `actors.environment` & `environment_protection` | Precedence collision + multi-attempt & branch-policy holes found | ADV-1 (Pair 1A), ADV-4 |
| 4. AD-15 total disposition precedence (1 → 6) + `incident_recovery` trigger | 3 concrete divergent input tuples found | ADV-2 |
| 5. AD-15 `release-verification-handoff.deferred.json` & AD-4/AD-8 logical diff key | Diff key sound (1 low nuance); deferred sentinel has 2 medium holes | ADV-5, ADV-7 |
