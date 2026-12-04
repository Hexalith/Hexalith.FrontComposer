# Required upstream dependency (G2 / BUILD-REL-1): privilege-separated governed NuGet release contract

- **Raised by:** REL-2 on 2026-07-13; made mandatory by REL-3/REL-4 on 2026-07-15; amended by
  ratified GOV-1 on 2026-07-19, the finalized AD-19 architecture on 2026-09-09, and the FrontComposer
  Trusted Publishing amendment on 2026-11-19.
- **Target repository:** [Hexalith/Hexalith.Builds](https://github.com/Hexalith/Hexalith.Builds).
- **Target surface:** The literal-commit Hexalith.Builds composite/JavaScript actions in the
  authorized closure invoked by FrontComposer's read-only `.github/workflows/release.yml` builder and
  protected same-repository `.github/workflows/release-publish.yml` publisher. (The earlier
  cross-repository `.github/workflows/domain-release.yml` two-job reusable contract is retained as
  historical context only for this FrontComposer integration.)
- **Status:** successor actions revision required. Hexalith.Builds issue 17 was reopened and its
  immutable revision `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a` was owner-accepted on 2026-08-08.
  That revision is the AD-16 lineage anchor/predecessor; it is not evidence of the owner-accepted
  AD-19 Builds actions revision (`EXT-BUILDS-1`).
- **FrontComposer identities (reconciled 2026-11-16, Story 17.1; values are dated snapshots, so re-read
  the authority):** the [identity register](prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#2-dependency-governance-mechanism-moved-from-nfr-13--7--d-11) keeps five identities apart.
  - Lineage anchor: `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a`, above.
  - Release execution pin: held by `builds-execution-sha` in `.github/workflows/release.yml` and the
    `prepare-domain-release@` pin in `.github/workflows/release-publish.yml`. Snapshot 2026-11-16:
    `360a2b9c4e96809365a7de785be9a68152d5ac28`.
  - CI execution pin: held by `domain-ci.yml@` in `.github/workflows/ci.yml`. Snapshot 2026-11-16:
    `7d2019adf4591a2c320a9288f76fc5f0f6905f65`.
  - Post-release execution pin: held by the `.hexalith/builds-execution` checkout `ref:` in
    `.github/workflows/release-evidence.yml`. Snapshot 2026-11-16:
    `360a2b9c4e96809365a7de785be9a68152d5ac28`. The policy's `ci` and `post_release`
    `evaluator_authorizations` rows authorize the respective CI and post-release closures.
    The post-release rows remain non-conformant (NC-7, recorded 2026-09-08). Dated policy snapshot
    2026-11-16: all seven `post_release` rows name a Builds `domain-release.yml` reusable, while AD-12
    requires `reusable: null` and caller-reachable sources only. They include the row matching the
    current `release-evidence.yml` blob (sha256
    `5cc696fc168000e7d3995a2db3c415761c69e53be21497dffbb5989197a3f524`), whose reusable is
    unreachable because `release-evidence.yml` never calls it. NC-6 also remains open: the
    `release-evidence.yml` verify step reloads no policy and performs no `post_release`
    authorization, so no check consults these rows yet. NC-33 also remains open: verification/ledger
    decisions can execute ambient or candidate helper bytes rather than only the authorized closure.
  - Builds catalog gitlink: read with `git ls-tree <commit> references/Hexalith.Builds`. Snapshot
    2026-11-16: `65fd22f37b9fad64b595841923cdbe050563ab99`. It need not equal any execution pin.
  - Required Builds actions revision: EXT-BUILDS-1, the outcome requested below. It does not yet exist.
  - Candidate identities: each is bound to its own evidence.

  The execution pin this request named until 2026-11-16, `4eb33928a1d8c7775f97221cf9edc171db0cb5f8`,
  is historical. The caller switched away from it on 2026-10-04.
- **Required next upstream outcome:** an owner-accepted immutable Builds actions revision in the AD-16
  lineage (`EXT-BUILDS-1`) that supports FrontComposer's AD-19 split workflow topology
  (`release.yml` secretless builder and same-repository `release-publish.yml` protected publisher)
  exactly as the finalized GOV-1 spine and its 2026-11-19 Trusted Publishing amendment require.
- **Owners:** Hexalith.Builds owner + Release Owner for upstream acceptance; FrontComposer Architecture,
  Product Owner, and Release Owner for adoption.
- **Issue:** <https://github.com/Hexalith/Hexalith.Builds/issues/17> and acceptance record
  <https://github.com/Hexalith/Hexalith.Builds/issues/17#issuecomment-5226651759>.
- **Release impact:** the checked-in FrontComposer caller remains on a legacy publication-capable path.
  Since 2026-10-04 that path has been the repository-owned `release-publish.yml`. Its protected job runs
  the Builds `prepare-domain-release` action over the checked-out candidate. It is **not G-8
  conformant** and does not use `domain-release.yml`. Production releases must remain halted: the
  2026-11-19 authenticated readbacks (09:36/09:40 UTC) confirmed literal `false` at those times (NC-35),
  but four subsequent legacy release tags (`v6.0.1`, `v6.1.0`, `v6.2.0`, `v6.3.0`;
  `PUBLISHED_BASELINE_VERSION = "6.2.0"`) were published without a recorded exception or re-enable
  decision (NC-36), so a fresh authenticated NC-35 literal-`false` readback is required before G-8
  qualification while keeping the latest `Hexalith.Builds` revision; no current release is made compliant
  by protected-environment approval alone.
- **Repository boundary:** FrontComposer does not edit or commit shared Hexalith.Builds source. Upstream
  implementation and acceptance occur in the owning repository; FrontComposer later pins and
  pre-authorizes the accepted immutable closure through AD-12 delayed activation.

## Why

FR-24 requires the exact prepared packages and evidence to be validated, authorized, published, and
verified without allowing candidate-controlled code to hold product-publication authority. The legacy
and previously proposed governed jobs execute candidate restore/build/release behavior in a protected,
write-capable context. Environment approval authorizes a job; it does not isolate its credentials from
candidate code.

The accepted successor therefore separates candidate construction from publication. Compatibility,
graph provenance, exact-candidate handoffs, mandatory attestation or approved fallback, and durable
attempt evidence remain intact; only pinned candidate-free owner code may make the final authorization
and publication decision.

## Required Change

Under AD-19 and the 2026-11-19 Trusted Publishing amendment, **FrontComposer owns both workflows**:
`.github/workflows/release.yml` runs the secretless `build-publication-candidate` role, and the called
same-repository `.github/workflows/release-publish.yml` runs the protected
`publish-publication-candidate` role under `production` (owning the NuGet OIDC job identity).
**Hexalith.Builds supplies the owner-accepted pinned actions revision (`EXT-BUILDS-1`)** invoked by
those two workflows so candidate construction and protected publication stay privilege-separated.
Existing callers remain behaviorally unchanged until they explicitly adopt the pinned actions closure.
Neither role may delegate publication or candidate construction to an unpinned or nested reusable.

### 1. Secretless candidate builder

The FrontComposer `release.yml` job `build-publication-candidate` (invoking only the pinned builder actions from `EXT-BUILDS-1`):

- has no environment, publication secret, OIDC/attestation permission, or write scope;
- checks out only the authenticated AD-13 candidate with `submodules: false`;
- initializes only dependencies declared by FrontComposer's root `.gitmodules`, never recursively or
  through nested submodules;
- executes candidate restore/build/pack/release-planning only in this read-only boundary;
- prepares one package set and runs the FR-24 inventory, exact-package tests, consumer validation,
  checksums, SBOM, symbol evidence, and diagnostic early-denial checks against it;
- emits exactly one `publication-candidate-<run_id>-<run_attempt>` artifact containing the closed
  `hexalith.publication-candidate.v1` descriptor and every declared package/evidence/metadata byte; and
- never publishes, mints an attestation, seals a final manifest, or emits an authorization consumed by
  publication. Builder readiness and classification are denial-only diagnostics.

### 2. Protected candidate-free publisher

The FrontComposer same-repository `release-publish.yml` job `publish-publication-candidate` (invoking only the pinned publisher actions from `EXT-BUILDS-1` and pinned `NuGet/login`):

- is the only product-publication actor and runs under the caller-selected protected `production`
  environment;
- receives only its minimum token permissions and the environment-scoped OIDC/NuGet credential; it
  never uses `secrets: inherit`;
- executes only the pre-authorized FrontComposer workflow and pinned owner-controlled Builds actions
  in the selected closure and never checks out FrontComposer, imports candidate helpers, or executes
  an archive/package lifecycle hook, release configuration, plugin, installer, or candidate command;
- downloads the raw builder artifact by authenticated Release run/attempt, name, ID, and digest;
  enforces the AD-7 ZIP limits before extraction; verifies the descriptor, candidate, CI handoff,
  policy, evaluator, release plan, file inventory, sizes, digests, paths, and destination-name
  uniqueness; and treats every candidate byte as non-executable data;
- mints and verifies GitHub provenance attestation over every authenticated package digest, or validates
  the AD-9 run-bound approved-unsupported fallback when the active policy explicitly records
  `attestation_capability: unsupported`;
- prepares and seals `hexalith.release-evidence.v4`, performs complete offline/live verification and
  classification, and requires `publish_authorized=true` before setting `publication_started` and
  making the first NuGet or GitHub Release mutation;
- publishes only descriptor/manifest-authorized bytes, creates an immutable non-draft GitHub Release
  whose tag resolves to the authenticated candidate, and verifies NuGet.org repository signatures plus
  byte-equivalent normalized ZIP members other than the root `.signature.p7s`; and
- preserves the raw publication-candidate archive, descriptor, CI handoff, final manifest, and exactly
  one attestation bundle or fallback authorization as mandatory durable Release assets.

Attestation minting over authenticated package digests is evidence registration, not product
publication, and cannot authorize by itself. Author signing, a production PFX, and RFC 3161 author
timestamping were removed from the release contract by REL-5 on 2026-08-04. Candidate packages remain
author-unsigned and NuGet.org repository-signs uploads.

### 3. Exact handoffs, policy, and evaluator identity

- Release selection remains operator `workflow_dispatch` on the exact live `main` SHA and authenticates
  exactly one completed successful push run of both `ci.yml` and `quality.yml` for that candidate.
- CI emits `hexalith.dependency-release-handoff.v1`; its authenticated candidate remains the sole
  release-candidate authority.
- Every Release attempt emits `hexalith.release-verification-handoff.v3` under `if: always()`, carrying
  the selected quality run, original CI handoff, candidate, active policy, publication-candidate
  coordinate, release state, final manifest v4, attestation/fallback, assets, denial reason, and exact
  Release evaluator. The deferred sentinel is valid only when no CI handoff was authenticated.
- CI, Release, post-release, and incident-recovery evaluators must match one exact active-policy row and
  complete literal-commit closure. Candidate or later ambient default-branch code cannot make a
  publication, verification, ledger, or incident-recovery decision.
- The active policy authorizes FrontComposer's `release.yml` and same-repository `release-publish.yml`
  workflow blobs alongside the pinned Builds actions closure. Every Builds action pin,
  `builds-execution-sha`, and `.hexalith/builds-execution` checkout ref in the Release closure equals
  the same immutable AD-16 lineage commit (`EXT-BUILDS-1`).

### 4. Attempt truth, fallback, and incident recovery

- `frontcomposer.release-ledger-record.v2` assigns every authenticated attempt exactly one closed
  disposition. Observations are append-only and keyed by immutable Release/verification coordinates;
  an incident can never be replaced or weakened by a later green rerun or sign-off.
- Fallback authorization uses the canonical
  `hexalith.attestation-fallback-authorization.v3` record and binds one Release run/attempt, candidate,
  CI handoff, active policy, fallback digest, expiry, and exact `production` deployment approval. A
  retry or any graph/policy/workflow/package-set/run drift requires a new request and approval.
- If publication started but no complete immutable product Release exists, the separately authorized
  candidate-free `incident_recovery` closure preserves authenticated/quarantined evidence in a unique
  immutable reserved-namespace prerelease. It has no NuGet credential or product-release authority.
- Before retry or later dispatch, the Release Owner follows `docs/release-incident-response.md`: record
  acknowledgement and containment, set the publish gate false, preserve immutable evidence, rotate
  possibly exposed credentials, inventory every external effect, prefer unlisting, and issue any
  correction under a new version. Re-enable only after documented remediation, independent
  verification, and Release Owner approval.

## Deny-Only Publication Stop

`HEXALITH_RELEASE_PUBLISH_ENABLED` remains a common deny-only control. Any value other than literal
`true` prevents publication; it never grants authority and never compensates for an invalid candidate,
policy, evaluator, handoff, manifest, attestation/fallback, or privilege boundary. While the halt
requirement applies, FrontComposer requires literal `false`. Dated observations: the 2026-11-16 read
returned `true`; on 2026-11-19 authenticated readbacks at 09:36:24Z and 09:40:24Z UTC confirmed literal
`false` (satisfying NC-35 at those times), after which four additional legacy release tags (`v6.0.1`,
`v6.1.0`, `v6.2.0`, `v6.3.0`; `PUBLISHED_BASELINE_VERSION = "6.2.0"`) were published without a recorded
exception or re-enable decision.
A Release Owner or repository administrator must capture a fresh authenticated API literal-`false`
readback before G-8 qualification or any release approval/dispatch, while keeping the latest
`Hexalith.Builds` revision.
`true` never authorizes, and no bounded risk exception is approved.

**Observed nonconformance and post-halt legacy publications.** The 2026-11-16T15:55:29Z read returned
`true` (updated 2026-10-05T06:13:40Z); after the 2026-11-19 09:36/09:40 UTC literal-`false` readbacks,
four additional legacy release tags (`v6.0.1`–`v6.3.0`) were published without a recorded exception or
re-enable decision. All post-halt legacy publications — FrontComposer `v4.5.0` (2026-09-19) and `v4.6.0`
through `v6.3.0` (18 missing tags total from `v4.2.0` through `v6.3.0`) — retain NC-36 incident and Story
17.14 ledger obligations. The GOV-1 nonconformance register records this as NC-34 to NC-36, routed to the
Release Owner. This request changes no variable or workflow.

## GOV-1 Split Implementation Gate

The upstream revision is necessary but not sufficient. FrontComposer may claim adoption only after the
spine-defined **GOV-1 split implementation gate** passes. The gate requires the canonical
`frontcomposer.gov1-split-conformance.v1` packet retained in CI and independently retrieved and
rehash-verified at each required protected PR, a spine hash, exact
FrontComposer/Builds/policy/caller identities, authenticated checks and evidence runs, five passing
review lenses, a closed nonconformance register, and completion of the spine's owner-count approval
protocol: one unchanged protected-main PR with the sole Release Owner's GitHub-verified approval
commit when the active policy names one Release Owner (`len(release_owner_logins) == 1`), or an
unchanged protected-main evidence PR with independent Release Owner approval followed by a distinct
approval-projection PR when it names two or more Release Owners (`len(release_owner_logins) >= 2`).
Stale, mixed, unavailable, unsigned or unverified single-owner, direct-push, squashed/rebased, or
incomplete evidence fails closed.

The eight implementation closure bundles are:

1. Owner-accepted Builds actions revision (`EXT-BUILDS-1`) plus AD-12 delayed activation.
2. Authorized FrontComposer `release.yml` builder and same-repository `release-publish.yml` protected
   publisher implementing the exact two-role topology.
3. Removal of `production` from candidate/build jobs.
4. Publication-candidate production/authentication and hostile-candidate credential fixtures.
5. Handoff-v3, total classifier, and typed ledger migration.
6. Candidate-free final attestation/fallback, manifest-v4 classification, and publication.
7. Pinned post-release helper execution with no ambient or candidate helper.
8. Duplicate destination asset-name rejection.

## Unresolved Owner Decisions

- **Product Owner + Release Owner:** accept or revise AD-19, the production-release halt, and the current
  no-exception posture (PRD D-16/G-8).
- **Hexalith.Builds owner + Release Owner:** identify and accept the immutable Builds actions revision
  (`EXT-BUILDS-1`) entering AD-16 lineage.
- **Release Owner or repository administrator:** maintain the deny-only gate at literal `false` and
  capture a fresh pre-G-8 authenticated observation (following the 2026-11-19 09:36/09:40 UTC literal-`false`
  readbacks and subsequent post-halt legacy publications `v6.0.1`–`v6.3.0`).
- **Product Owner + Release Owner / Security:** the 2026-11-17 tabletop exercised the 15-minute
  acknowledgement / 60-minute containment targets and the 2026-11-29 digest-bound receipt approved the
  current `docs/release-incident-response.md` runbook
  ([November 29 runbook approval](tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#revised-runbook-approval-and-verification-confirmation--2026-11-29));
  GOV-I remains in review and Story 17.8 independent immutable preservation verification remains open
  before integration/retry.
- **Release Owner:** establish and verify the no-bypass protected-main ruleset required for conformance
  and ledger approvals.
- **Product Owner + Release Owner + Architect:** no bounded risk exception exists. Any future exception
  requires a separate dated decision naming scope, expiry, evidence, compensating controls, and
  revocation trigger.

## Bounded Contingency

If the shared contract cannot land before a required release, stop. A FrontComposer-owned contingency
is permitted only by a new dated Architect + Release Owner decision that records equivalent
graph/policy/evaluator/split-role/handoff/manifest/attestation/evidence proofs, scope, approvers, expiry,
revocation and migration triggers, and closure through the same implementation gate. GOV-1 grants no
such contingency.

## FrontComposer credential design — 2026-11-19

For FrontComposer, the deliverable is an exact Builds action closure that supports the caller-owned protected publishing workflow. The original cross-repository reusable contract remains historical context for this integration. [GOV-1 amendment](architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#frontcomposer-trusted-publishing-amendment--2026-11-19)
