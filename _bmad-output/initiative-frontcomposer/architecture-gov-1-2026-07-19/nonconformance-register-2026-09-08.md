# GOV-1 Spine Update — Implementation Nonconformance Register (through 2026-09-09)

Hand-off to the implementation backlog. Each row is a place where the code at HEAD `3534155e` (reconciled
2026-11-29; originally baselined at `053b2008` on 2026-09-08/2026-09-09) does
not honor the amended `architecture-gov-1-2026-07-19.md` (AD ids stable). The spine is the authority; these are
not spine defects. Detail and file:line evidence live in
`reviews/review-code-drift-update-2026-09-08.md` (NC-1..NC-17),
`reviews/review-code-drift-validate-2026-11-29.md` (2026-11-29 HEAD `3534155e` refresh and NC-37..NC-39),
and the adversarial/security/rubric
update reviews (AU/SU/RU ids). The finalized 2026-09-09 spine (amended 2026-11-19 and updated 2026-11-29) advances the target to handoff v3,
manifest v4, the candidate-builder/protected-publisher split, run-bound fallback authorization, and
durable incident recovery. No implementation status changed during source reconciliation. Suggested
order follows the split closure bundles below rather than the legacy row order.

| # | AD | Where | Code today | Spine requires | Size |
| --- | --- | --- | --- | --- | --- |
| NC-1 | AD-9 | `eng/release_evidence.py` `classify_release_payload` | At `3534155e`, `bind_live_fallback_digest` has been removed (2026-11-13 denial fix), but legacy repository-variable fallback classification still runs instead of AD-9 run-bound `workflow_dispatch` `attestation-fallback-request` / `hexalith.attestation-fallback-authorization.v3` verification. | Compare immutable AD-9 run-bound `hexalith.attestation-fallback-authorization.v3` (candidate-free in `release-publish.yml`); fail closed on inequality, drift, retry, or absence. `fallback-digest` stays as the operator tool. | M |
| NC-2 | AD-9, AD-12 | `.github/workflows/release.yml` prepare env; `eng/release_prepublish.py` classify argv | At `3534155e`, `vars.RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256` is now forwarded in `.github/workflows/release.yml:299` and shape-checked in `eng/release_prepublish.py:523–526`, but legacy repo-var fallback inputs still replace AD-9 run-bound `workflow_dispatch` `attestation-fallback-request` / v3 authorization. | Replace legacy repo-var fallback forwarding with AD-9 `workflow_dispatch` `attestation-fallback-request` and candidate-free `hexalith.attestation-fallback-authorization.v3` validation in `release-publish.yml`; empty or drifted inputs fail closed. | S |
| NC-3 | AD-9 | `tests/eng/test_release_evidence_v2.py` | Drift fixture exercises `fallback_complete` only. | Production-path fixture: valid digest, then graph/policy/workflow-definition mutation each yields `publish_authorized=false`; absent value blocks. | S |
| NC-4 | AD-12, AD-13 | `.github/workflows/ci.yml` create-ci step | Exit 2 (no active-policy `ci` row) is treated as success. | Gate failure on push; never a soft deferral (DW-1795). | S |
| NC-5 | AD-12, AD-15 | `.github/workflows/release.yml` create-release step | Exit 2 on an unpublished attempt exits 0 and writes only `.deferred.json`. | `.deferred.json` is reserved for "no authenticated CI handoff"; an unauthorized release evaluator is a gate failure that still uploads the artifact under `if: always()`. | S |
| NC-6 | AD-15 | `.github/workflows/release-evidence.yml` verify step | `verify-release` without `--root`, no policy reload, no `post_release` authorization, no run-coordinate check. | Reload the exact base policy, `draft-evaluator --stage post_release`, `require_evaluator_authorized`, compare `release_run` to API coordinates and record both conclusions. | M |
| NC-7 | AD-12, AD-15 | `eng/dependency-graph-policy.json` `evaluator_authorizations.post_release` | Five rows name an unreachable `domain-release.yml` reusable and none matches the HEAD caller blob. | Rows with `reusable: null`, caller-reachable closure only, current caller blob; prune stale rows via the two-phase pattern. | S |
| NC-8 | AD-12, AD-13 | `eng/dependency_handoff.py`, `eng/workflow_source_closure.py` | `reusable` must be an object; `require_reusable_edge=False` adds the reusable as an extra root; sort key dereferences `reusable.*`. | Nullable `reusable` for `post_release` only; closures contain only caller-reachable sources; rows sorted by `(caller.repository, caller.workflow_path, caller.blob_sha256, closure_digest)`, `caller.blob_sha256` unique per stage (AU-6, SU-9). | M |
| NC-9 | AD-15 | `.github/workflows/release-evidence.yml` download steps | Verifies the CI-handoff copy embedded in the Release artifact only. | Independently download the CI artifact; its raw SHA-256 must equal `ci_handoff.evidence_sha256` and the copy's hash; the copy never authenticates (AU-5). | M |
| NC-10 | AD-15, AD-18 | `.github/workflows/release-evidence.yml` ledger steps; `eng/release_disposition.py` | Two ad-hoc `jq` shapes, string run ids, ignores AD-15 verification, no actors. | One closed `frontcomposer.release-ledger-record.v2` shape with integer coordinates, `evaluator`, `actors`, `environment_protection`, `publish_gate_variable`; `compliant-candidate` only when AD-15 verified; raw SHA-256 recorded (AU-7, AU-9, SU-4). | M |
| NC-11 | AD-13 | `eng/release_evidence.py` `--source-proof`; `eng/release_prepublish.py` | `hexalith.dependency-release-source.v1` may act as candidate/graph/policy authority. | Remove the source-proof authority path from prepare/verify; keep `create-source`/`verify-source` as CI diagnostics. | S |
| NC-12 | AD-18, AD-15 | `.github/workflows/release-evidence.yml`; `eng/release_disposition.py` | No actor, triggering actor, or environment-approval evidence. | Post-release verifier records `actors` and `environment_protection` in the ledger record from the run, deployment-review, and `environments/production` APIs (read-only). Sealed manifest and AD-15 handoff stay closed. | S |
| NC-13 | AD-18 | `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs` | Static assertions cover trigger, environment, secret name, artifact names only. | Assert from the caller blobs and the reusable blob at `reusable.commit`: no `pull_request_target`; workflow-level `contents: read`; no `actions: write`; caller write scopes exactly `{contents, id-token, attestations, issues, pull-requests}`; write-scoped reusable jobs bind `environment: ${{ inputs.environment-name }}`; caller passes `production`; secretless governance/build jobs; `if-no-files-found: error` on uploads (AU-8). | S |
| NC-14 | AD-5 | `tests/eng/test_dependency_graph.py` | Determinism only, no golden literal. | Golden canonical-bytes and `graph_digest` literal fixture pinning the escape set. | S |
| NC-15 | AD-12 | Governance / `tests/eng/test_release_evidence_v2.py` | Definition-file lists not pinned member-by-member. | Pin both lists' membership and `fallback_invalidation_fingerprints()` keys == list ∪ `{helper_version}`. | S |
| NC-16 | AD-16, AD-12 | `eng/dependency-graph-policy.json` rows with `reusable.commit == 0a3508b3…` | Pre-authorized closures for a Builds commit never pinned. | Release Owner decision: prune, or record as an unused lineage member. | S |
| NC-17 | AD-12 | `.github/workflows/ci.yml` zero-base branch | Dead `policy_commit="$CANDIDATE"` branch. | Remove; the candidate policy never selects the evaluator. | S |
| NC-18 | AD-13 | `eng/release_contract.py select-ci`; `.github/workflows/release.yml` | At `3534155e`, `eng/release_contract.py` (`select_release_prerequisites`, L231–308) and `.github/workflows/release.yml` (L67–69) authenticate `.github/workflows/quality.yml` alongside `ci.yml` locally, but handoff-v3 / split `release-publish.yml` integration and live conformance closure remain open. | Carry the authenticated `quality_run` projection into handoff v3 and manifest v4 through the split builder/publisher and close under the conformance gate (AU-2). | S |
| NC-28 | AD-12, AD-17, AD-18 | `.github/workflows/ci.yml` `dependency-governance` job; `quality.yml` Gate 2b | Trust-bearing Governance assertions, including the legacy manifest-shape pins, run only in `quality.yml`, outside the authorized closure. | Execute the trust assertions inside `ci.yml` `dependency-governance`, pin manifest v4 and the AD-18 split boundary there, and keep `quality.yml` as a deny-only precondition recorded as `quality_run`. | M |
| NC-29 | AD-15 | `.github/workflows/release.yml` emit step; `eng/dependency_handoff.py`; `eng/release_disposition.py` | `published` is derived from job success and the verifier does not inspect GitHub/NuGet when reported false. | Handoff v3 carries the owner-controlled `publication_started` marker and `publish_gate_variable`; the verifier reconciles authenticated job state, marker, and external APIs for every started attempt, mapping any mismatch or incomplete side effect to `partial-publish-incident`. | M |
| NC-30 | AD-16 | Governance | Lineage predicate not verified anywhere. | Governance walks the first-parent policy-blob history on `main` and verifies every pinned Builds commit satisfies the AD-16 lineage predicate back to `a8a50859` (AU2-8). | M |
| NC-19 | AD-15, AD-19 | `eng/dependency_handoff.py` release-handoff producer/verifier; `release.yml` emitter | Handoff v1 lacks selected quality-run, publication-candidate, prepublication-denial, manifest-v4/attestation projection, exact split topology, and correct `publication_started` semantics. | Migrate atomically to `hexalith.release-verification-handoff.v3`; authenticate the independent CI artifact and publication-candidate; derive `publication_started` from the owner-controlled pre-side-effect marker; require exactly one split builder/publisher job; map malformed/missing topology to the total AD-15 classifier. | L |
| NC-20 | AD-12, AD-13 | `.github/workflows/ci.yml` dependency-governance job (PR path); `eng/workflow_source_closure.py` | Closure never recomputed outside unit tests; a hand-edited `actions` row passes. | PR gate recomputes each added/changed evaluator row's closure from exact blobs and fails closed on `actions`/`closure_digest` difference (RU-4). | M |
| NC-21 | AD-13 | `eng/workflow_source_closure.py` checkout-injection regex | Counts only literal Builds checkouts; a second checkout, other repository, mutable ref, or `run:` write into `.hexalith/builds-execution` is not rejected. | Any other step writing into that path fails closed; match over raw blob text, comment lines included (SU-2, AU-16). | S |
| NC-22 | AD-13 | `eng/release_contract.py builds` | Asserts `uses:@sha` and `builds-execution-sha:` only. | Assert every `.hexalith/builds-execution` checkout `ref:` in `release.yml` before protected credentials; Governance asserts `release-evidence.yml` (AU-10). | S |
| NC-23 | Consistency | `eng/release_contract.py`, `eng/release_evidence.py` catalog lookups | Catalog identity resolved by literal path `references/Hexalith.Builds`. | Resolve the unique depth-1 edge whose `repository` equals the Builds identity from the graph (AU-11). | S |
| NC-24 | AD-9 | `eng/release_evidence.py` `fallback_invalidation_fingerprints` | Hashes working-tree bytes; substitutes `sha256("missing")`. | Hash the exact blob at the candidate commit; missing blob fails closed, no sentinel (AU-12). | S |
| NC-25 | AD-14, AD-17 | `eng/release_evidence.py` publication-oriented commands | Accept legacy manifest schemas beyond audit-only paths. | `prepare-manifest`, `classify-release`, `seal-manifest`, `fallback-digest`, `verify-prepared`, and `publish` accept v4 only; v2/v3 remain byte-preserved audit/verification inputs and are never resealed, upgraded, or fallback-eligible. | M |
| NC-26 | AD-15 | `eng/release_disposition.py classify` | Falls back to the run `head_sha` as candidate for a governed attempt lacking a handoff candidate. | Run `head_sha` authenticates the coordinate and names the candidate of a non-governed disposition only; a governed attempt without a handoff candidate is an incident (CU-3). | S |
| NC-27 | Deferred | Repository settings | At `3534155e`, `.github/CODEOWNERS` exists in the repository, while the no-bypass `main` branch ruleset and `production` environment admin-bypass hardening (`can_admins_bypass: false`) remain open (`spec-g8-split-publisher-credential-contract.md` L67, L85). | Release Owner action: `main` ruleset without bypass actors requiring PR + CI/Governance checks + owner-count review/signature rules over policy, `eng/*.py`, and the workflows, plus `production` environment `can_admins_bypass: false` (`main`-only); protection state recorded in the ledger (SU-1). | S |
| NC-31 | AD-15, AD-19 | Release-handoff/descriptor asset validation | Duplicate destination asset names can be accepted when hash/size differ. | Reject duplicate non-null `asset_name`/asset names before any side effect and add hostile producer/verifier fixtures. | S |
| NC-32 | AD-13, AD-16, AD-18, AD-19 | FrontComposer Release caller and pinned Builds actions closure | Caller selects a legacy publication-capable path; the prior governed job also combines candidate execution with protected publication authority. | Obtain and pre-authorize an owner-accepted `Hexalith.Builds` implementation-actions revision (`EXT-BUILDS-1`) supporting FrontComposer's `split-publication-v1` topology, then switch in a later governed change to exactly one secretless `release.yml` builder and one protected candidate-free same-repository `release-publish.yml` publisher. Do not flip the legacy mode. | L |
| NC-33 | AD-12, AD-15, AD-18 | Post-release and incident-recovery evaluator execution | Verification/ledger decisions can execute ambient or candidate helper bytes rather than only the exact authorized closure. | Execute only pinned `post_release`/`incident_recovery` closure bytes, record that evaluator separately from historical Release provenance, and reject ambient/default-branch or candidate helpers before any ledger/recovery decision. | M |
| NC-34 | AD-13, AD-16, AD-18, AD-19 | `.github/workflows/release.yml` `release` job → `.github/workflows/release-publish.yml` (appended 2026-11-16, Story 17.1; observed at FrontComposer `eddca353d566554af527064925798ec827e07c36`) | Since FrontComposer commit `2670339e8b748a8264d433f49f8544e5e41cded2` (2026-10-04) the caller delegates to the repository-owned publisher and pins no `domain-release.yml`. Its protected `production` job checks out the candidate and runs `Hexalith/Hexalith.Builds/Github/prepare-domain-release@` at the `builds-execution-sha` commit, then Semantic Release. The job holds `id-token: write` and `contents: write`, and when the flag enables publication it also holds a NuGet OIDC key. Dated snapshot 2026-11-16: `360a2b9c4e96809365a7de785be9a68152d5ac28`. The executable policy authorizes this path: the `release` `evaluator_authorizations` rows in `eng/dependency-graph-policy.json` name FrontComposer `release-publish.yml` at `c97156de9a6472553a6a86270a0a6e893de6e2e0`, `2670339e8b748a8264d433f49f8544e5e41cded2` and `31c6ecd0dc36c6e970ac1f10ea1187f4c6f2dd9a`, with Builds actions at `360a2b9c4e96809365a7de785be9a68152d5ac28`. The path is legacy and not G-8 conformant. | Routed to the Release Owner for disposition. Replace the path only through the owner-accepted `EXT-BUILDS-1` `Hexalith.Builds` implementation-actions revision paired with FrontComposer's candidate-free same-repository `release-publish.yml` and the GOV-B to GOV-H switch (NC-32). Until then no source may call it conformant. | L |
| NC-35 | AD-18, Adoption and Release Eligibility | Repository variable `HEXALITH_RELEASE_PUBLISH_ENABLED` (appended 2026-11-16, Story 17.1) | Authenticated API read 2026-11-16T15:55:29Z: literal `true`, updated 2026-10-05T06:13:40Z. The 2026-09-09 read was also `true`, updated 2026-08-06. No bounded risk exception is approved. | During the halt the value must be literal `false`, a deny-only stop; `true` never authorizes. Routed to the Release Owner or a repository administrator, who sets literal `false` and records an authenticated read. Story 17.1 changes no variable. | S |
| NC-36 | AD-15, AD-18, Deferred incident runbook | GitHub Releases `v4.6.0` (2026-10-05T07:55:31Z) through `v6.3.0` (2026-11-28T10:20:42Z): `v4.6.0`, `v4.7.0`–`v4.7.6`, `v5.0.0`, `v6.0.0`, plus post-2026-11-19 tags `v6.0.1` (`c1aea173`, 2026-11-19T15:49:19Z), `v6.1.0` (`0e109f10`, 2026-11-23), `v6.2.0` (`6a349b82`, 2026-11-25), and `v6.3.0` (`1df797a8`, 2026-11-28); `PUBLISHED_BASELINE_VERSION = "6.2.0"` (appended 2026-11-16, Story 17.1; updated 2026-11-29 at `3534155e`) | Fourteen versions (`v4.6.0`–`v6.3.0`) were published after the NC-34 caller switch without an approved exception — including ten through `v6.0.0` observed on 2026-11-16 (when the `hexalith.frontcomposer.contracts` NuGet flat-container index listed all ten) and four additional legacy release tags (`v6.0.1`, `v6.1.0`, `v6.2.0`, `v6.3.0`) published after the 2026-11-19 09:36/09:40 UTC NC-35 literal-`false` readbacks without a recorded exception or re-enable decision. `v4.5.0` (2026-09-19) was also published after the 2026-09-09 halt adoption through the then-legacy Builds reusable; total missing G-1 tags from `v4.2.0` through `v6.3.0` is 18. | Routed to the Release Owner. Story 17.2 owns the incident disposition under `docs/release-incident-response.md`. Story 17.14 owns append-only, attempt-keyed ledger rows for every publication-capable attempt that G-1 requires across all 18 missing tags (`v4.2.0`–`v6.3.0`), none relabelled compliant, plus per-attempt run IDs, candidate SHAs, and the bytes of all eight packages. A green run, the flag value, or environment approval never authorizes them, even retroactively. | M |
| NC-37 | AD-4, AD-8 | `eng/dependency_graph.py:861–865,950` (`_logical_edge_map`, `diff_graphs`) (appended 2026-11-29 at `3534155e`) | `_logical_edge_map` builds a dict comprehension keyed by the 3-tuple `(owner_repository, path, repository)`, silently overwriting any depth-1/depth-2 collision, and `diff_graphs` serializes `changes[*].key` without `"depth"`. | Key logical diff edges by the 4-tuple `(depth, owner_repository, path, repository)` with fail-closed duplicate-key rejection, and serialize `changes[*].key` as `{depth, owner_repository, path, repository}` with unit/collision fixtures. | S |
| NC-38 | AD-12, AD-19 | `eng/release_evidence.py:157–175` (`FALLBACK_INVALIDATION_FILES`) (appended 2026-11-29 at `3534155e`) | `FALLBACK_INVALIDATION_FILES` omits `.github/workflows/release-publish.yml` (present in `RELEASE_DEFINITION_FILES:132`) and `eng/publication_candidate.py` (also absent from `RELEASE_DEFINITION_FILES`). | Include `.github/workflows/release-publish.yml` and `eng/publication_candidate.py` in `FALLBACK_INVALIDATION_FILES` (and `eng/publication_candidate.py` in `RELEASE_DEFINITION_FILES`) and pin both lists via Governance fixture (NC-15). | S |
| NC-39 | AD-18 | `.github/workflows/ci.yml:48`, `release.yml:22,178,223,334,404`, `release-publish.yml:21`, `release-evidence.yml:26` (appended 2026-11-29 at `3534155e`) | Every checked-in governed workflow job specifies `runs-on: ubuntu-latest`. | Pin GitHub-hosted runner labels to `ubuntu-24.04` across all governed workflows and assert the pin in Governance (AD-18). | S |

## GOV-1 Split Closure Bundles

Each row is independently required by the spine's GOV-1 split implementation gate. A bundle closes
only with authenticated evidence in the canonical conformance packet; planning-source agreement or a
green legacy run is not closure.

| Bundle | Required closure | Register coverage | Status |
| --- | --- | --- | --- |
| SCB-1 | Owner-accepted `Hexalith.Builds` implementation actions (`EXT-BUILDS-1`) and AD-12 delayed activation | NC-16, NC-20, NC-30, NC-32 | Open |
| SCB-2 | FrontComposer caller switch and exact one-builder/one-publisher topology | NC-19, NC-22, NC-29, NC-32, NC-34 | Open |
| SCB-3 | Remove `production`, secrets, OIDC/attestation permissions, and write scopes from candidate/build jobs; pin `ubuntu-24.04` runners | NC-13, NC-32, NC-34, NC-39 | Open |
| SCB-4 | Produce/authenticate `hexalith.publication-candidate.v1`, enforce AD-7 archive bounds, and prove hostile candidates cannot access credentials or publish | NC-19, NC-29, NC-32, NC-37 | Open |
| SCB-5 | Migrate to handoff v3, the total attempt classifier, independent CI authentication, and one typed append-only ledger producer | NC-5, NC-6, NC-9, NC-10, NC-12, NC-18, NC-19, NC-26, NC-29 | Open |
| SCB-6 | Candidate-free final attestation/fallback, manifest-v4 sealing/classification, and publication | NC-1, NC-2, NC-3, NC-11, NC-15, NC-24, NC-25, NC-32, NC-38 | Open |
| SCB-7 | Execute post-release and incident-recovery decisions only from pinned candidate-free closures and preserve immutable incident evidence | NC-6, NC-7, NC-8, NC-27, NC-33 | Open |
| SCB-8 | Reject duplicate destination asset names across descriptor and durable Release assets | NC-31 | Open |

## Companion Reconciliation State

- Reconciled 2026-09-09: parent `architecture.md`, FC-DEP-1, the GOV-1 story, the G2 request, PRD
  projection/addendum, and `epics.md` now project AD-19, handoff v3, manifest v4, run-bound fallback,
  append-only attempt evidence, incident recovery, and the split implementation gate.
- Still outside this documentation-only update: `sprint-status.yaml`, `deferred-work.md`, all source,
  policy, test, workflow, and GitHub-settings changes. Their stale planning/status text or implementation
  behavior does not weaken this register or close a bundle.
- Appended 2026-11-16 (Story 17.1, GOV-SRC-1): rows NC-34 to NC-36. Earlier rows and the bundle table
  are unchanged. NC-34 closes with NC-32 through SCB-2/SCB-3. NC-35 closes on the Release Owner's
  authenticated literal-`false` read (GOV-ACCEPT-1/OI-12). NC-36 closes through Story 17.2's incident
  disposition and Story 17.14's ledger rows. The gate's closed-register requirement covers all three.
- Clarified 2026-11-16 (Story 17.1 review follow-up): NC-35 closes when the Release Owner or a
  repository administrator sets literal `false` and records a subsequent authenticated API read of
  literal `false` with its server timestamp (GOV-ACCEPT-1/OI-12). This clarifies the Release-Owner-only
  observer shorthand above; all existing rows and companion history are preserved.
- Reconciled 2026-11-29 (HEAD `3534155e`): refreshed `Code today` descriptions in `NC-1`, `NC-2`, `NC-18`,
  and `NC-27` against HEAD `3534155e`; updated `NC-36` and the NC-35 addendum below to record the four
  post-2026-11-19 legacy release tags (`v6.0.1`–`v6.3.0`; 18 missing tags total from `v4.2.0` through
  `v6.3.0`); appended open rows `NC-37` (4-tuple fail-closed logical diff keys), `NC-38`
  (`FALLBACK_INVALIDATION_FILES` missing `release-publish.yml` and `eng/publication_candidate.py`), and
  `NC-39` (`runs-on: ubuntu-24.04` pin); and noted that historical `Spine requires` wording in `NC-13`,
  `NC-21`, and `NC-22` is superseded by the finalized 2026-11-29 spine (delegated scopes restricted to
  `{contents, id-token, attestations}` without `issues`/`pull-requests`, strict YAML AST closure
  parsing instead of raw-text regex, and external literal-40-hex `uses:` instead of
  `.hexalith/builds-execution/` in `release-publish.yml`, `release-evidence.yml`, and
  `release-incident-preservation.yml`).

### NC-35 stop observation on 2026-11-19

The authorized repository administration session authenticated as `jpiquot` set
`HEXALITH_RELEASE_PUBLISH_ENABLED` to literal `false` for
`Hexalith/Hexalith.FrontComposer`. A separate authenticated GET returned HTTP 200,
the literal value `false`, and `updated_at=2026-11-19T09:36:24Z`. The server
`Date` was 2026-11-19T09:36:24Z. The session verified the readback again at local
UTC 2026-11-19T09:40:23Z, with HTTP 200 and server `Date` 2026-11-19T09:40:24Z.

That satisfied the NC-35 literal-false observation requirement as of the 2026-11-19
09:36/09:40 UTC readbacks. The earlier true observations remain in the register.
Release run
[44384083969, attempt 1](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/44384083969/attempts/1)
on `314940556b02f4b0d20bbb4f7525338d354279a2` was terminal and cancelled, with
the `release` job skipped. A paginated inventory of `release.yml` returned no
nonterminal runs.

**Post-2026-11-19 update (observed at HEAD `3534155e`, 2026-11-29):** after the
2026-11-19T09:40:24Z literal-`false` readback, four additional legacy release tags
(`v6.0.1` at `c1aea173`, `v6.1.0` at `0e109f10`, `v6.2.0` at `6a349b82`, and `v6.3.0`
at `1df797a8`; `PUBLISHED_BASELINE_VERSION = "6.2.0"`) were published without a
recorded exception or re-enable decision. All post-halt legacy publications (`v4.5.0`
through `v6.3.0`; 18 missing tags total from `v4.2.0` through `v6.3.0`) retain their
NC-36 incident history and Story 17.14 ledger obligations, and a **fresh authenticated
NC-35 literal-`false` readback** is required before G-8 qualification while keeping the
latest `Hexalith.Builds` revision. G-8, GOV-ACCEPT-1/2, and the separate incident and
re-enable decisions remain open.
