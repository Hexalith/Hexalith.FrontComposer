---
id: SPEC-gov-1
companions:
  - owner-decisions.md
  - ../../planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md
  - ../../planning-artifacts/architecture.md
  - ../../contracts/shared-catalog-dependency-governance-2026-07-19.md
  - ../../planning-artifacts/g2-hexalith-builds-inline-pre-publish-gate-request.md
  - ../../implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md
  - ../../planning-artifacts/prd.md
sources: []
---

> **Canonical contract.** This SPEC and the files in `companions:` are the complete,
> preservation-validated contract for what to build, test, and validate. The finalized 2026-11-29
> GOV-1 architecture spine (LF SHA-256
> `b26a74f574e7ec622c42793c40a22f4b9e8b846dea4bfce9e10d11fb1826b79c`) is authoritative for mechanism;
> `AD-1` through `AD-19` plus `AD-12a` retain their stable IDs.

# GOV-1 Shared-Catalog Compatibility, Dependency Provenance, And Governed Publication

## Why

GOV-1 prevents legitimate dependency-pointer changes from failing solely because their identities
changed while ensuring every release remains reproducible from exact committed inputs. It must also
prevent candidate-controlled code from sharing publication authority: one authenticated CI-tested
candidate is built without secrets in `release.yml`, then only pinned candidate-free owner code in
same-repository protected `release-publish.yml` executing owner-accepted `Hexalith.Builds`
implementation actions may attest, classify, publish, verify, and preserve durable attempt evidence.

## Capabilities

- **CAP-1**
  - **intent:** Validate shared-catalog compatibility semantically while recording a deterministic bounded committed-object dependency graph and bounded consumer source projections as provenance.
  - **success:** Compatible pointer advances pass, incompatible catalogs fail with exact edge diagnostics, graph identity is sealed without a commit or fingerprint allowlist, graph diffs key logical edges by `(depth, owner_repository, path, repository)` without depth-1/depth-2 self-reference collisions (AD-4/AD-8), and `AD-12a` bounded consumer source projections and two-revision `consumer_projection_transition` upgrades emit `hexalith.consumer-source-projection.v1` under prior-base policy while preserving raw depth-1/2 edges and keeping inventory-only identities untrusted.
- **CAP-2**
  - **intent:** Carry one authenticated CI-tested candidate through governed release and independent verification.
  - **success:** Handoff v3, manifest v4, and ledger v2 together preserve the exact candidate, active base policy, quality run, 4-member-caller wire evaluator closures (`{repository, workflow_path, commit, blob_sha256}` projected to 3-member policy-lookup `{repository, workflow_path, blob_sha256}` per AD-12/AD-13), publication candidate, attestation or fallback, assets, and final disposition across every attempt.
- **CAP-3**
  - **intent:** Separate candidate construction from protected product publication.
  - **success:** Candidate-controlled code executes only in the secretless read-only builder in `release.yml`, while the candidate-free protected same-repository `release-publish.yml` publisher under `production` executes only owner-accepted `Hexalith.Builds` implementation actions (`builds_execution_sha`), authenticates the artifact as data, performs final attestation or fallback validation, seals and classifies manifest v4, exchanges OIDC for a one-hour NuGet key only after authorization, and alone can publish.
- **CAP-4**
  - **intent:** Authorize fallback only for one authenticated Release run and attempt when attestation capability is explicitly unsupported.
  - **success:** The publisher accepts only an unexpired run-bound authorization v3 matching the candidate, CI handoff, active policy, fallback digest, production approval, and Release coordinates (`run_attempt == 1`); drift or retry requires new authorization.
- **CAP-5**
  - **intent:** Classify every governed Release attempt and preserve durable, monotonic evidence for failures and incidents.
  - **success:** Handoff v3 or the closed `hexalith.release-verification-handoff-deferred.v1` sentinel supplies authenticated attempt state (`release_run.run_attempt == 1` required for non-incident dispositions) to the total Priority 1–6 classifier, ledger observations are append-only with closed `actors.environment.review_state` (`not-requested` for verified skipped publishers without inventing approval, `approved` mandatory whenever the publisher enters `production`), incidents cannot be overwritten by later green observations, and every Priority 1 `partial-publish-incident` (including `publication_started=true` with zero external bytes and/or missing required artifacts) is preserved in an immutable incident evidence Release before retry.
- **CAP-6**
  - **intent:** Gate split-publication adoption on authenticated implementation and review evidence.
  - **success:** The GOV-1 split implementation gate accepts only the canonical `frontcomposer.gov1-split-conformance.v1` packet and approval protocol defined by the spine, enforcing the stage-scoped equality map (`evidence_runs.ci` against `evaluator_authorizations.ci`, `evidence_runs.gate_frozen_release` against Release `builds_commit` and `caller_blob_sha256`, and `evidence_runs.verification` with `verification.ledger_artifact` against the authenticated Release attempt and independent `post_release` evaluator so distinct active-policy CI and Release Builds pins remain valid), with every required closure row closed and no Critical or High nonconformance. Approval follows `len(release_owner_logins)` (one non-squashed protected-main PR with a GitHub-verified sole-owner commit signature and live CI-artifact check when `len == 1`; two protected-main PRs with distinct author/approver and both live checks re-fetching CI artifacts when `len >= 2`). The owning story records coordinates, hashes, and the approval. Expired evidence requires a new complete qualification.

## Constraints

- `AD-1` through `AD-19` plus `AD-12a` are authoritative and retain their current IDs; any summary ambiguity resolves to the finalized 2026-11-29 spine (`b26a74f574e7ec622c42793c40a22f4b9e8b846dea4bfce9e10d11fb1826b79c`).
- GOV-1 changes no runtime or public API behavior, generated output, package inventory, dependency versions, or UX.
- Under the 2026-11-19 FrontComposer same-repository trusted-publishing topology, `release.yml` runs the secretless read-only builder (`build-publication-candidate`) and same-repository `release-publish.yml` runs the candidate-free protected publisher (`publish-publication-candidate`) under `production` using owner-accepted `Hexalith.Builds` implementation actions (`builds_execution_sha`, distinct from the FrontComposer workflow signer digest and Builds catalog gitlink). Builder results can deny early but never authorize; final publication authority resides only in pinned candidate-free protected publisher code.
- `AD-12a` bounded consumer source projections (`consumer_source_projections`) and reviewed two-revision `consumer_projection_transition` upgrades activate only under AD-12 prior-base policy, emit `hexalith.consumer-source-projection.v1`, preserve raw depth-1/2 v1 edges, and never grant global trust, acquisition, or whole-owner materialization to inventory-only identities.
- Runtime handoff and ledger evaluators carry the 4-member wire `caller` (`{repository, workflow_path, commit, blob_sha256}`) hashed into `definition_digest`, whereas AD-12 policy lookup projects `caller` to 3 members (`{repository, workflow_path, blob_sha256}`) for `closure_digest` matching; same-repository `release-publish.yml` rows may pre-authorize the identical blob at a prior reviewed merged commit while runtime authentication requires `caller.commit == reusable.commit == candidate` (AD-12/AD-13).
- Graph diffs key logical edges by the 4-tuple `(depth, owner_repository, path, repository)` and fail closed on duplicate logical keys, keeping depth-1 and depth-2 self-references distinct while ignoring depth-1 `owner_commit` for unchanged comparison (AD-4/AD-8).
- New publication uses `hexalith.release-verification-handoff.v3`, closed deferred sentinel `hexalith.release-verification-handoff-deferred.v1`, `hexalith.release-evidence.v4`, `hexalith.publication-candidate.v1`, `frontcomposer.release-ledger-record.v2`, `frontcomposer.release-ledger-solo-signoff.v1` (strictly when `len(release_owner_logins) == 1`) or two-PR `frontcomposer.release-ledger-signoff.v1` (when `len >= 2`), and the run-bound fallback authorization v3 defined by the spine. Legacy evidence remains audit-only.
- Repository controls follow `len(release_owner_logins)`: `production` always enforces `can_admins_bypass: false`, nonempty `required_reviewers`, `main`-only deployment policy, and `prevent_self_review: true` when `len >= 2`; the no-bypass `main` ruleset always requires PRs, required live checks, and non-squashed governance merges, enforcing `require_signed_commits: true` with `0` required reviews when `len == 1` (no custom GitHub App secret) and `>= 1` approving review plus `CODEOWNERS` when `len >= 2` (AD-15/AD-18/Deferred).
- Attempt classification, ledger recording, and incident recovery follow AD-15's strict total ordered Priority 1–6 precedence (`partial-publish-incident` → `deferred-no-ci-handoff` → `missing-artifact` → `rejected-before-publication` → `non-compliant` → disjoint `gate-frozen` / `no-releasable-commits`), with `publication_started=true` resolving to Priority 1 even with zero external bytes and/or missing required artifacts whenever full `compliant-candidate` verification fails. Governed non-incident attempts require `release_run.run_attempt == 1`; `actors.environment` is `null` strictly on unavailable/malformed APIs and otherwise carries closed `review_state` in `{not-requested, approved, missing-approval, unexpected-approval}`, with verified skipped-publisher attempts (all three GitHub Actions caller-skip shapes) recording `review_state: "not-requested"`, `approvers: []`, non-null `environment_protection`, and `incident: null` (AD-15/AD-18).
- Same-job candidate build/publication, author signing, production PFX custody, and RFC 3161 author timestamps are superseded. Author-unsigned candidates still require GitHub provenance attestation or the approved unsupported fallback and NuGet.org repository-signature verification.
- Production releases remain halted until Product and Release owners accept AD-19, the finalized 2026-11-29 spine/reconciled source digests, and the halt posture (`GOV-ACCEPT-1/2`), an owner-accepted `Hexalith.Builds` implementation-actions revision enters the AD-16 lineage, Story 17.8 independently verifies immutable incident preservation (`GOV-I` closes), the no-bypass protected-main ruleset and `production` protection are verified, the GOV-1 split implementation gate passes, and a separate Release Owner re-enable decision is recorded.
- `HEXALITH_RELEASE_PUBLISH_ENABLED` is deny-only and must remain literal `false` during the halt; it can never authorize publication. Dated 2026-11-19 authenticated readbacks satisfy the NC-35 literal-`false` observation as of that date without clearing NC-36 post-halt incident history or authorizing re-enablement.

## Non-goals

- Implementing code, policies, tests, workflows, dependency changes, submodule changes, or GitHub settings as part of this specification update.
- Traversing dependency edges below depth 2 or making the BUILD-CAT-1 marker mandatory without separate approval.
- Authorizing a FrontComposer-owned contingency or bounded risk exception without the separate dated owner decision required by the spine.
- Treating source reconciliation, prior green runs, or builder-produced evidence as implementation-gate closure.

## Success signal

An exact candidate with a compatible dependency graph can traverse CI, the secretless `release.yml`
builder, the protected candidate-free same-repository `release-publish.yml` publisher executing
owner-accepted `Hexalith.Builds` implementation actions, and post-release verification with handoff
v3 (or the closed deferred sentinel when no CI handoff was authenticated), manifest v4, run-bound
authorization, exact published-byte verification, and durable attempt evidence; a hostile, drifted,
incomplete, or stale path fails closed before publication or becomes an immutable incident. GOV-1 is
complete only when the canonical stage-scoped split implementation gate independently authenticates
that behavior and every owner acceptance condition is closed.

## Open Questions

- **OD-1 (`G-8` / `GOV-ACCEPT-1/2`):** Have Product Owner and Release Owner accepted AD-19 (including the 2026-11-19 same-repository trusted-publishing topology), the finalized 2026-11-29 spine and reconciled source digests, the production-release halt, and the current no-exception posture?
- **OD-2 (`NC-36` / re-enable):** Following the time-bound 2026-11-19 authenticated literal-`false` NC-35 readbacks, when will the NC-36 post-halt incident and Story 17.14 ledger obligations (v4.5.0–v6.0.0) close and the Release Owner issue a separate re-enable decision once all G-8 gates pass?
- **OD-3 (`EXT-BUILDS-1` / `AD-16`):** Which immutable `Hexalith.Builds` implementation-actions revision for FrontComposer's `split-publication-v1` protected publisher is accepted by the Builds and Release owners into the AD-16 lineage?
- **OD-4 (Story 17.8 / `GOV-I`):** The finalized spine cites the November 17 tabletop and its acknowledgement and containment targets. The successor digest-bound receipt approves the current runbook. When will Story 17.8 independently verify immutable incident preservation and close `GOV-I` review? [November 29 runbook approval](../../implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md#revised-runbook-approval-and-verification-confirmation--2026-11-29)
- **OD-5 (Repository controls):** When will the Release Owner establish and verify the no-bypass protected-main ruleset (PR required, required live checks, `require_signed_commits: true`, `0` required reviews while `len(release_owner_logins) == 1`, flipping to `>= 1` plus `CODEOWNERS` at `len >= 2`) and `production` environment protection (`can_admins_bypass: false`, `main`-only) required for conformance and ledger approvals?
