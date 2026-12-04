---
name: "GOV-1 dependency provenance"
type: "architecture-spine"
purpose: "build-substrate"
altitude: "epic"
paradigm: "bounded committed-object graph"
scope: "GOV-1 shared-catalog compatibility and dependency provenance"
status: "final"
created: "2026-07-19"
updated: "2026-11-29"
binds: ["GOV-1", "parent:approved-gov-1-amendment", "parent:semantic-catalog-compatibility", "parent:fr-24-exact-artifact-pipeline", "parent:pre-publication-authorizes-only", "parent:ownership-boundaries", "parent:build-rel-1-governed-reusable-mode", "parent:no-runtime-or-ux-change"]
sources: ["_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/contracts/shared-catalog-dependency-governance-2026-07-19.md", "_bmad-output/implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md", "_bmad-output/initiative-frontcomposer/g2-hexalith-builds-inline-pre-publish-gate-request.md", "_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-09-08.md", "_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-09-09.md", "_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/validation-report-2026-11-21.md", "_bmad-output/initiative-frontcomposer/implementation-readiness/implementation-readiness.md", "https://git-scm.com/docs/git-ls-tree", "https://git-scm.com/docs/git-config#Documentation/git-config.txt---blobltblobgt", "https://docs.python.org/3/library/json.html", "https://docs.python.org/3/library/hashlib.html", "https://docs.github.com/en/actions/reference/workflows-and-actions/contexts", "https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows", "https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments", "https://docs.github.com/en/actions/how-tos/reuse-automations/reuse-workflows", "https://docs.github.com/en/actions/tutorials/store-and-share-data", "https://docs.github.com/en/actions/concepts/security/artifact-attestations", "https://docs.github.com/en/rest/actions/workflow-runs", "https://github.com/actions/attest", "https://github.com/actions/upload-artifact/blob/main/README.md"]
companions: ["_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/contracts/shared-catalog-dependency-governance-2026-07-19.md", "_bmad-output/initiative-frontcomposer/g2-hexalith-builds-inline-pre-publish-gate-request.md", "_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md", "_bmad-output/initiative-frontcomposer/prd-addendum-2026-09-08/prd-addendum-2026-09-08.md", "_bmad-output/implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md", "_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/nonconformance-register-2026-09-08.md", "_bmad-output/initiative-frontcomposer/spec-gov-1/spec-gov-1.md", "_bmad-output/initiative-frontcomposer/spec-gov-1/owner-decisions.md"]
title: "Architecture Spine — GOV-1 Dependency Provenance"
---

# Architecture Spine — GOV-1 Dependency Provenance

> **Current McpCli disposition (Story 5.11 candidate):** `Hexalith.McpCli` owns the target agent-facing transport; legacy FrontComposer MCP surfaces are historical migration sources outside this GOV-1 provenance spine. The K13 `frontcomposer inspect`/`migrate` compiler is retained local tooling under merged AI.Tools plan 1.2.0, never retired or migrated to generic diagnostics. [Compatibility inventory and removal criteria](../../../README.md#legacy-compatibility-surfaces)

## Design Paradigm

**Bounded committed-object graph.** GOV-1 models dependency provenance from an explicit FrontComposer
commit as a closed-world, depth-bounded graph read from immutable Git objects. Semantic compatibility
is evaluated over selected catalog bytes; exact graph identity is sealed separately as provenance.
Release consumes exactly one authenticated CI-tested revision, and every trust input activates only
from an already-merged revision, never from the candidate under evaluation.

```mermaid
flowchart LR
    R[FrontComposer commit] -->|depth 1| M[Root-selected module commits]
    M -->|depth 2| N[Direct nested dependency commits]
    N -. excluded from v1 .-> H[Deeper historical edges]
    R --> G[Semantic catalog validation]
    M --> G
    G --> E[Graph evidence]
    E --> S[Sealed release manifest]
```

## Inherited Invariants

This spine defines the GOV-1 mechanism that the parent FR-24 architecture projects. The September 9 decision separated the builder and publisher. The November 19 amendment selects the FrontComposer-owned protected workflow and its Builds actions. Story 17.1 recorded the November 16 source reconciliation. GOV-ACCEPT-2 reviews the exact source digests that will be accepted.

| Inherited | From parent | Binds here |
| --- | --- | --- |
| Approved GOV-1 amendment: `hexalith.dependency-graph.v1` is bounded to depth 1 + depth 2 | `architecture.md` Key Invariants | AD-1 boundary; deeper edges need a new schema. |
| Shared-catalog compatibility is semantic, never a hard-coded SHA allowlist | `architecture.md` Key Invariants | AD-6 separation of compatibility and provenance. |
| FR-24 exact-artifact pipeline: validate the one prepared package set with inventory, tests, consumer checks, checksums, SBOM, and symbol evidence; seal, classify, and publish only those authorized bytes | `architecture.md` FR-24 Release Evidence Architecture | AD-9 ordering; AD-13/AD-17 propagation; AD-19 builder evidence and publisher boundary. |
| Only pre-publication authorization may authorize; post-publication verification never authorizes | `architecture.md` FR-24 Release Evidence Architecture | AD-9, AD-15 fail-closed evidence. |
| Hexalith.Builds owns shared workflows, implementation actions and the catalog marker. FrontComposer owns its Release workflows, evidence, verification and publication of authorized bytes. The Release Owner owns production approval, credentials, exceptions and incident response. | `architecture.md` FR-24 Release Evidence Architecture | AD-15 ledger, AD-16 lineage, AD-18 approval, Deferred runbook items. |
| BUILD-REL-1 governed intent: the pinned reusable is opt-in/default-off for existing callers, preserves root-only non-recursive initialization, and publishes only the exact author-unsigned candidate packages after mandatory attestation or approved fallback; NuGet.org repository-signs them | G2 request (BUILD-REL-1), REL-5 (2026-08-04), and `architecture.md` FR-24 Release Evidence Architecture; author signing and the same-job mechanism are superseded | AD-13, AD-16, AD-18, AD-19. |
| GOV-1 alters no runtime, API, package inventory, or UX | `architecture.md` FR-24 Release Evidence Architecture | AD-11 scope. |

## Adoption and Release Eligibility

**G-2 and G-8 remain open.** Keep production halted. The current protected workflow still checks out and executes the candidate (NC-34). The November 19 authenticated readbacks at 09:36 and 09:40 UTC satisfied the NC-35 literal-false observation at those times, but four additional legacy release tags (`v6.0.1`, `v6.1.0`, `v6.2.0`, `v6.3.0`; `PUBLISHED_BASELINE_VERSION = "6.2.0"`) were subsequently published after 2026-11-19T09:40Z without a recorded exception or re-enable decision; all post-halt legacy publications (`v4.5.0` through `v6.3.0`, 18 missing tags total from `v4.2.0` through `v6.3.0`) retain their NC-36 incident history (Story 17.14), and a fresh authenticated NC-35 literal-`false` readback is required before G-8 qualification while keeping the latest `Hexalith.Builds` revision. [NC-35 readbacks](nonconformance-register-2026-09-08.md#nc-35-stop-observation-on-2026-11-19)

Keep `HEXALITH_RELEASE_PUBLISH_ENABLED=false` while the split is unqualified. The flag can only deny publication. The user selected the credential design on November 19. Production eligibility requires the exact Builds actions revision accepted by its owner and the Release Owner, delayed policy activation, the candidate-free implementation, verified incident preservation, the full conformance gate and GOV-ACCEPT-1/2. Re-enabling also requires the separate Release Owner decision. No bounded exception has been approved. A future exception requires a dated Product Owner, Release Owner and Architect decision specifying scope, expiry, compensating controls and revocation trigger. [Milestone gates](../prd-frontcomposer/prd-frontcomposer.md#01-v10-readiness-milestone-gates)

## FrontComposer Trusted Publishing amendment — 2026-11-19

The user selected the same-repository OIDC design in the
[credential decision](../../implementation-artifacts/spec-g8-split-publisher-credential-contract.md). This is the selected
implementation target. GOV-ACCEPT-1 and GOV-ACCEPT-2 still require the exact
reviewed source identities, and the production hold remains in effect. The
November 19 authenticated literal-false readback (and subsequent `v6.0.1`–`v6.3.0` post-halt accounting) is in the
[nonconformance register](nonconformance-register-2026-09-08.md#nc-35-stop-observation-on-2026-11-19).

The amendment governs the FrontComposer implementation of AD-12/13/16/17/18/19 below. Historical evidence retains the workflow and signer identities of the topology that produced it.

- **AD-13, AD-18, AD-19 job boundary.** `release.yml` authenticates current
  `main`, successful push CI and Quality, and the run-bound CI handoff, and runs an
  unprotected pre-call gate verifying both `candidate:.github/workflows/release.yml`
  and `candidate:.github/workflows/release-publish.yml` against the active prior-base
  policy before scheduling `release:`. Its read-only builder packs once, seals the
  artifact inventory, and uploads the AD-19 candidate artifact. A distinct called
  `release-publish.yml` in `Hexalith/Hexalith.FrontComposer` owns the single protected
  job under `production` with constant concurrency `governed-release-nuget-production`
  (zero candidate inputs). It has no FrontComposer checkout, executes only the
  authorized workflow and exact pinned actions, and uploads run-bound
  `publication-started-*` and `if: always()` `release-publisher-evidence-*` artifacts so
  failure outcomes survive dropped `workflow_call.outputs`. Candidate scripts and
  packages are never executed by the publisher or by the candidate-free
  `emit-verification-handoff` job.
- **AD-12, AD-13, AD-16 workflow authorization.** The Release row binds both
  exact FrontComposer workflow blobs and every reachable action. A same-commit
  reusable may be pre-authorized by the identical blob from a prior reviewed
  commit. Runtime verification authenticates its actual commit and hash as
  defense-in-depth alongside human workflow-diff review before `production` approval.
  `builds_execution_sha` is the one owner-accepted Builds actions commit; it must
  equal each Builds implementation pin in the Release closure and satisfy AD-16
  lineage (FrontComposer first-parent active-base policy history, `Hexalith.Builds`
  Git ancestry from `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a`, and the closed
  qualifying Builds action-path allowlist). A catalog gitlink, historical publisher
  pin, or unrelated action cannot admit it. The policy must land before the caller
  selects the closure. During staging, a call carrying legacy inputs must fail
  before any publication credential.
- **AD-17 and AD-19 provenance.** The v4 manifest retains `caller`,
  `reusable`, and `builds_execution_sha`. Here `reusable` is the exact
  FrontComposer `.github/workflows/release-publish.yml` at the candidate
  commit for the local reusable call. Bind the attestation Fulcio X.509
  `BuildSignerURI`, `BuildSignerDigest`, `BuildConfigURI`, `SourceRepositoryID`,
  and `RunInvocationURI` (plus pinned Sigstore TUF root and Rekor/RFC 3161
  timestamping) separately from `runDetails.builder.id`, and verify exact package
  subjects through the pinned trust closure. The signer digest and Builds action
  digest are separate.
- **AD-18 and AD-19 credentials.** The publisher verifies `run_attempt == 1`, live
  `GET /environments/production` (`main`-only branch policy, `can_admins_bypass: false`,
  nonempty `required_reviewers`, `prevent_self_review` when `len >= 2`), live
  `/approvals` Release Owner authorization (and `approver != actor` when `len >= 2`),
  the literal deny-only flag, CI handoff, candidate archive + inner `.nupkg`/`.snupkg`/`.nuspec`,
  policy/closure identities, and attestation/fallback authorization BEFORE its
  protected `NuGet/login` step. The GitHub OIDC exchange identifies FrontComposer,
  `release-publish.yml`, and `production`. Its one-hour key is passed only to the
  pinned publication action. The builder receives no credential. G-8 still requires
  incident preservation, protected-main review, unchanged-candidate checks, the
  conformance packet and approval projection, and every existing gate.

## Invariants & Rules

### AD-1 — `[ADOPTED]` v1 graph boundary

- **Binds:** GOV-1 graph collection, CI diffing, manifest preparation, live verification, and fixtures.
- **Prevents:** collectors independently choosing root-only, direct-nested, or historical-transitive scope.
- **Rule:** `hexalith.dependency-graph.v1` contains every gitlink at the explicit FrontComposer root
  commit as depth 1 and every gitlink in each exact root-selected repository commit as depth 2. Edges
  below depth 2 are outside v1. Census counts are evidence, never acceptance criteria. Complete
  historical traversal requires a new schema and approval.

  **Implementation at `3534155e` (unchanged since `61dcd07f`).** Collection and acquisition retain the direct CiCd gitlink but skip its nested inventory when CiCd has no consumer source projection. Platform’s projection still traverses its nested inventory. This exception in the collector falls short of the approved AD-1 boundary and requires reconciliation before claiming complete evidence. [Collector](../../../eng/dependency_graph.py) · [Regression fixtures](../../../tests/eng/test_dependency_graph.py)

### AD-2 — `[ADOPTED]` committed objects are authoritative

- **Binds:** graph collectors, catalog validators, CI, pre-publication and post-publication verification.
- **Prevents:** provenance changing with the ambient index, nested checkout HEADs, or mutable worktrees.
- **Rule:** accept an explicit repository identity and 40-hex root commit; read trees, committed
  `.gitmodules`, policies, workflows, and catalogs from exact Git objects after verifying each entry's
  Git tree mode is regular file (`100644`, rejecting `120000` symlinks, `160000` gitlinks, and
  `040000` trees). Parse `.gitmodules` strictly via `git config --no-includes --blob`, rejecting
  duplicate `url` or `path` keys within a single submodule section and requiring a 1:1 bijection
  between `.gitmodules` entries and tree gitlinks. Never clone candidate URLs, move submodule HEADs,
  or initialize nested submodules to construct evidence. The only working-tree read GOV-1 permits is
  the root-only catalog formatting gate of AD-6, which is a gate, not evidence.

### AD-3 — `[ADOPTED]` repository resolution is closed-world

- **Binds:** every graph node and edge.
- **Prevents:** candidate-controlled URLs expanding trust or resolving one repository under multiple names.
- **Rule:** resolve only the explicit FrontComposer root identity and identities explicitly trusted
  by the active policy revision selected by AD-12. Approved depth-2 targets may be absent from the
  root `.gitmodules`; this does not promote them to depth-1 owners or permit nested initialization.
  AD-12a permits only sealed inventory recording without resolving its inventory-only identities.
  Identity is the trust key; the gitlink path is graph evidence, not policy data, and the policy
  `local_path` is acquisition data only. Normalization is ordered: accept `https://github.com/<owner>/<repo>`,
  `git@github.com:<owner>/<repo>`, or `ssh://git@github.com/<owner>/<repo>` with scheme and host
  matched case-sensitively; reject any port, userinfo, query, fragment, percent escape, control
  character, leading `-` on owner/repo segments, or extra/dot segment; strip exactly one trailing `/`, then exactly one terminal `.git`
  (case-sensitive); then lowercase owner and repository only; a normalized repository segment still
  ending in `.git` is rejected. Duplicate normalized identities or duplicate paths in one `.gitmodules`
  fail closed. Gitlink paths are byte-exact, never case-folded, and reject leading `-` or `:` segments.

### AD-4 — `[ADOPTED]` v1 edge identity and deterministic order

- **Binds:** collectors, diffs, offline verification, live verification, and test fixtures.
- **Prevents:** duplicate suppression, unstable array order, and incompatible graph digests.
- **Rule:** record every depth-1/2 edge, including self/back-reference edges, before object-read or
  catalog-validation deduplication. Physical edge uniqueness in the graph envelope is
  `(owner_repository, owner_commit, path)`; owner object reads deduplicate by `(repository, commit)`
  without suppressing edges. Because depth 1 has one explicit root owner and AD-3 forbids duplicate
  normalized identities or duplicate paths within one `.gitmodules`, every depth-2 `owner_repository`
  appears at most once at depth 1 and therefore carries at most one `owner_commit` at depth 2; the
  AD-8 logical diff key `(depth, owner_repository, path, repository)` is therefore also unique in
  every valid v1 graph, keeping depth-1 and depth-2 edges distinct even when a root self-references an
  earlier commit of its own repository. Each edge contains `owner_repository`, `owner_commit`, `path`,
  `repository`, `commit`, and `depth`; Builds edges additionally contain raw-byte `catalog_sha256` and
  nullable `catalog_contract_version`. Sort by
  `(depth, owner_repository, owner_commit, path, repository, commit)` using ordinal comparison.

### AD-5 — `[ADOPTED]` v1 canonical material and digest

- **Binds:** graph producers, manifest seals, fallback invalidation, and every verifier.
- **Prevents:** two conforming implementations hashing different bytes for the same logical graph.
- **Rule:** the envelope has exactly `{schema, root:{repository,commit}, edge_count, edges,
  graph_digest}`; `schema` is exactly `hexalith.dependency-graph.v1` and `edge_count == len(edges)`.
  An edge is a Builds edge iff `repository == github.com/hexalith/hexalith.builds` (a v1 constant that
  the collector also asserts equal to policy `builds_identity`; offline verification uses the constant
  and needs no policy). A non-Builds edge has exactly the six AD-4 members; a Builds edge has exactly
  those six plus `catalog_sha256` and `catalog_contract_version`. Reject missing or unknown members,
  duplicate JSON member names at any nesting level, JSON booleans where integers are required, and
  depths other than integer 1 or 2. Values are ASCII-only: strict lowercase 40-hex commits, strict
  lowercase 64-hex SHA-256, normalized relative POSIX paths, and a `catalog_contract_version` of JSON
  `null` or a token matching `[A-Za-z0-9][A-Za-z0-9._-]{0,63}` until BUILD-CAT-1 tightens it.
  **Digest inputs.** For a policy, catalog, workflow or spine file identity, hash the Git blob bytes at the named repository, commit and path. For a CI archive, hash the original downloaded archive. For a packet, output, report or sidecar identified as an archive member, hash its exact extracted bytes from the authenticated run and attempt. JSON files can carry both an external file identity and an internal digest over a schema-defined projection.
  **Canonical bytes** for a digest over a schema-defined structured value are the UTF-8 result
  of Python 3.12+ standard-library (3.12.3 on GitHub-hosted `ubuntu-24.04`, 3.14.4 local; all GOV-1
  Python modules remain 3.12+ stdlib-compatible)
  `json.dumps(value, ensure_ascii=True, allow_nan=False, sort_keys=True, separators=(",", ":"))`,
  with no BOM or trailing newline. Closed schemas admit only JSON null, booleans, integers in the
  inclusive interoperable range `0..9007199254740991` (identifiers and run coordinates start at 1),
  strings, arrays, and objects; a narrower AD-7/schema bound wins, negative and floating-point values
  are forbidden, and boundary/overflow golden vectors are mandatory. Any JSON-equivalent alternate
  spelling is noncanonical: quotes use `\"`, backslashes use `\\`, U+0008/U+0009/U+000A/U+000C/U+000D
  use `\b`/`\t`/`\n`/`\f`/`\r`, other C0 controls and non-ASCII BMP code points use lowercase
  `\uXXXX`, supplementary code points use lowercase UTF-16 surrogate pairs, and `/` plus printable
  ASCII other than quote/backslash are literal. Cross-language golden vectors cover every escape
  class, DEL, BMP, and supplementary code points. `graph_digest` is SHA-256 over the canonical bytes
  of `{schema, root, edge_count, edges}`. This is project canonicalization v1, not RFC 8785. V1
  requires Git SHA-1 object format; 40-hex identity validation enforces it and a future schema may add
  SHA-256 object IDs.

**Policy regression example.** At FrontComposer `8199bcf7def7d9ddb39b1704429ba611d59fc08e`, the Git blob for `eng/dependency-graph-policy.json` has SHA-256 `ca0b7b7210c592d8431f8042ab350cd360ff255ccada6181804cffb3cdf5d43f`. Its parsed value has AD-5 digest `7a8cadff9a47a35c845fe7e65d3acd0f21d321dd5629f3e35ed565d656bdb023`. The policy-file field accepts the first value and rejects the second. Adding JSON whitespace changes the file hash while preserving the canonical digest of the value.

### AD-6 — `[ADOPTED]` compatibility and provenance are separate

- **Binds:** semantic validators, Governance tests, graph evidence, and release classification.
- **Prevents:** commit/catalog fingerprints becoming compatibility allowlists.
- **Rule:** hash raw catalog blob bytes and parse those same bytes for the applicable semantic
  package/import/marker contract. Semantic validity decides compatibility; commit and fingerprint
  changes appear in provenance and graph diff only. The marker is `null` until BUILD-CAT-1 supplies it
  and a separate migration approval makes it mandatory. Blob load/parse/hash caches by Builds
  `(repository, commit)`; semantic evaluation runs for every selector edge; evidence and diagnostics
  retain every selector and its catalog path. The Python graph engine is the single canonical
  semantic-policy implementation; C# Governance invokes its machine result and retains repository-wide
  MSBuild ownership assertions rather than reimplementing catalog policy. Every owner of a Builds
  selector resolves to exactly one named semantic profile in the active policy; a missing, duplicate,
  or implicit profile fails closed. Profile identifiers and rows are policy seed, not spine content.
  The BOM/CRLF formatting check applies to the root catalog only and reads the root working tree as a
  formatting gate.

### AD-7 — `[ADOPTED]` bounded traversal fails closed

- **Binds:** collectors, contract-tree materialization, workflow closure, and all verification modes.
- **Prevents:** partial graphs, unbounded resource use, and silent evidence loss.
- **Rule:** within depths 1-2, fail on missing/unavailable objects, missing or duplicate mappings,
  unknown identities, duplicate edges, malformed inputs, unavailable catalogs, or any resource ceiling.
  Measure before decoding/parsing and fail before consuming beyond a ceiling: use `cat-file -s` before
  bounded blob reads and stream `ls-tree -r -z --full-tree` under both byte and edge ceilings. Deeper
  edges are excluded by AD-1, not reported as unresolved. The inclusive v1 ceilings, stated once here
  and mirrored by policy `resource_limits` and boundary fixtures, are:

  | Surface | Ceiling |
  | --- | --- |
  | Graph edges (cumulative across the whole graph, checked per record) | 4,096 |
  | Raw `ls-tree` output per owner commit | 64 MiB |
  | Raw committed `.gitmodules` blob | 1 MiB |
  | Raw catalog blob | 4 MiB |
  | Contract-tree materialization: regular files / per blob / summed | 16,384 / 16 MiB / 256 MiB |
  | Workflow source closure: depth / unique blobs / per blob / total | 16 / 256 / 1 MiB / 16 MiB |
  | Publication-candidate archive: raw / members / per-member uncompressed / total uncompressed | 512 MiB / 256 / 128 MiB / 1 GiB |
  | Publication-candidate archive: per-member and aggregate compression ratio / path depth / UTF-8 path bytes | 100:1 / 8 segments (max 7 `/`) / 240 |
  | Non-candidate governance archives (handoffs, ledger, publisher evidence, packet): raw / members / uncompressed | 16 MiB / 16 / 64 MiB |

  Contract-tree materialization rejects symlinks, gitlinks, special modes, and unsafe paths before
  extraction. Archive `path depth` is the `/`-separated segment count (`len(path.split("/")) <= 8`,
  so a root file has depth 1 and at most 7 `/` separators are permitted). Every downloaded Actions
  artifact (publication-candidate, handoffs, publisher evidence, ledger, and conformance packet) is
  retrieved through the authenticated Actions REST archive endpoint with its streaming hard stop; an
  action that auto-extracts the artifact is forbidden before this scan. The scanner streams the ZIP
  central directory and enforces every archive cap before extraction (mirroring policy
  `resource_limits` archive keys `max_candidate_archive_raw_bytes`, `max_candidate_archive_members`,
  `max_candidate_member_uncompressed_bytes`, `max_candidate_total_uncompressed_bytes`,
  `max_candidate_compression_ratio`, `max_archive_path_depth`, `max_archive_path_utf8_bytes`, and
  `max_governance_archive_*`). For each member, compression ratio is
  `uncompressed_size / max(compressed_size, 1)` and aggregate ratio is
  `sum(uncompressed_size) / max(sum(compressed_size), 1)` using central-directory integer sizes;
  zero-byte members have ratio zero and central-directory/header overhead is excluded. Streamed CRC,
  compressed-size, and uncompressed-size results must agree with the central directory and any local
  header/data descriptor, and each member's Local File Header (LFH) filename, compression method, and
  general-purpose bit flags must byte-equal its Central Directory (CD) entry. The scanner rejects
  overlap, encryption, inconsistent ZIP64 fields, unreferenced prepended/inter-entry/trailing
  polyglot bytes or dual EOCD records, undeclared/non-regular members, and any ratio or size over its
  limit, then materializes only declared regular members into a fresh bounded temporary directory; it
  never follows archive paths or links. Network acquisition has no v1 byte ceiling; it is bounded by
  the trusted remote set and the job timeout (see Deferred).

### AD-8 — `[ADOPTED]` CI uses one explicit revision model

- **Binds:** pull-request graph diff and affected-module gates.
- **Prevents:** comparing one candidate SHA while building another or executing candidate-controlled commands.
- **Rule:** for pull requests, `event_base = github.event.pull_request.base.sha`, the candidate is
  `github.sha` (the merge revision primary CI already built), and `merge_base = git merge-base
  event_base github.sha` must equal `event_base` or the run fails closed; the checkout used for the
  merge-base computation carries full history, and a depth-1 fetch is never the sole source. For
  pushes, compare the non-zero `github.event.before` with `github.sha`; a zero/unavailable base takes
  the fail-closed full-affected diagnostic path of AD-12. Record all revisions and collect/build the
  same candidate. Diff logical edges keyed by `(depth, owner_repository, path, repository)` (serialized
  in diff evidence as closed `changes[*].key` `{depth, owner_repository, path, repository}`); any
  duplicate logical diff key within the base or candidate graph fails closed rather than overwriting an
  edge, preserving distinct depth-1 and depth-2 entries when a root self-references a prior commit of
  its own repository. **Unchanged relation:** two logical edges with the same
  `(depth, owner_repository, path, repository)` key are unchanged iff every member except a depth-1
  `owner_commit` is equal (depth-2 edges compare all members, including `owner_commit`); any other
  difference is `changed`; a key present on one side only is `added`/`removed`. A graph is unchanged
  iff every logical edge is unchanged and none is added or removed. Classify depth-1 changes first:
  added/changed edges build the candidate target, removed edges build FrontComposer root, and an
  added/changed/removed depth-1 edge subsumes every depth-2 change owned by its prior/candidate module.
  Remaining depth-2 changes build their candidate owner or collapse to FrontComposer root when that
  owner is absent. When a depth-1 `added`/`changed`/`removed` edge targets an active AD-12a
  `consumer_source_projections` owner (whose own disposition is `evidence-only`), additionally add
  its `consumer_repository` (`github.com/hexalith/hexalith.frontcomposer`) to the affected-build set.
  Deduplicate by canonical identity; an unchanged graph builds no module. When
  resolving affected-module build commits, FrontComposer root always materializes at the explicit
  candidate root commit (never at a historical self-referenced commit), while any non-root module
  selected at multiple distinct depth-1 commits fails closed. Mandatory diff fixtures pin a
  previous-root self-selector with a change at only one depth (depth-1 only and depth-2 only) and
  assert both non-colliding diff keys and the exact affected owner. Argv and evidence-only dispositions come
  from the active policy registry; every `build` row is a standalone Release-configuration build with
  NuGet-resolved dependencies (`Configuration=Release`, `UseNuGetDeps=true`), and candidates supply no
  executable policy. Each build materializes the exact candidate owner commit in isolation; whenever
  `consumer_repository` is materialized and an active AD-12a projection is selected at the candidate
  root, the materializer additionally extracts the exact two sealed `source_files` blobs into the
  projection's `source_root_property` paths (never the umbrella tree); an
  edge-bound Builds target additionally extracts the bounded contract tree from the exact candidate
  Builds commit into the listed gitlink path and re-verifies the catalog SHA-256 without initializing
  that nested repository.

### AD-9 — `[ADOPTED]` offline structure and live identity are distinct verification modes

- **Binds:** manifest preparation, sealing, fallback invalidation, pre-publication and post-publication verification.
- **Prevents:** a structurally valid manifest being accepted after repository/catalog drift, and a fallback approval surviving the drift it was recorded against.
- **Rule:** the complete pre-publication order is authenticate raw archive and descriptor → verify all
  declared bytes and AD-7 caps → mint and verify attestation or authenticate an approved fallback →
  prepare → seal → offline verify → live verify → classify → set the owner-controlled publication
  marker → publish. No later step may run when an earlier one failed. Offline verification parses JSON with
  duplicate-member rejection, enforces the closed AD-5/AD-17 schemas, and validates types, uniqueness,
  ordering, counts, and digests. Live verification additionally resolves the sealed root commit,
  reconstructs the v1 graph, and compares every edge and raw catalog hash. **Fallback approval
  digest:** `sha256(canonical({"definition": definition, "package_set": package_set_fingerprint,
  "dependency_graph": graph_digest, "dependency_policy": policy_sha256,
  "workflow_definition": workflow_provenance.definition_digest}))`, where `package_set_fingerprint` is
  the SHA-256 of the raw committed Git blob bytes of `candidate:eng/release-package-inventory.json`
  (never a working-tree read and never a sentinel), and `definition` is exactly the closed AD-12
  `FALLBACK_INVALIDATION_FILES` map `{relative POSIX path: 64-hex sha256}` plus one `helper_version`
  key and no other key. Each fingerprint is the SHA-256 of the exact blob at the candidate commit
  (for a path under a gitlink, at the selected gitlink commit); working-tree bytes are never hashed
  and a missing blob fails closed with no sentinel. In `split-publication-v1`, `helper_version` is
  SHA-256 over the UTF-8 bytes of the pinned `Hexalith.Builds` publisher helper's `__version__` string
  (matching `manifest.helper_version.version` and covered by the exact AD-12/AD-18/AD-19 evaluator
  closure, so deliberate behavior changes bump `__version__`, and no file named `helper_version` may
  appear in the list). A mandatory cross-unit fallback-digest golden vector pins `definition`,
  `package_set_fingerprint`, `helper_version`, and `fingerprints_sha256` across FrontComposer operator
  tooling and the candidate-free `Hexalith.Builds` publisher. `workflow_definition` is the
  combined CI+Release digest of AD-17, which hashes the candidate's exact push-CI handoff.

  The `workflow_dispatch` input `attestation-fallback-request` is the unpadded RFC 4648 base64url of
  one AD-5 canonical `hexalith.attestation-fallback-request.v1` record exactly
  `{schema, candidate, ci_run, reason, requested_by, created_at, expires_at, fingerprints_sha256,
  authority}`. `ci_run` is `{repository, workflow_path, run_id, run_attempt}`, `reason` is literal
  `github-attestations-unavailable`, `requested_by` equals the authenticated dispatching actor,
  timestamps obey the Consistency Conventions, and expiry is later than creation by at most 24 hours.
  `authority` is `{policy_commit, policy_sha256}` for the active policy; `fingerprints_sha256` equals
  the digest above;
  `candidate`/`ci_run` equal the authenticated handoff; and the active base policy must explicitly say
  `attestation_capability: unsupported`; on this public GitHub.com repository it is `supported`, so no
  runtime action, network, permission, validation, or verification error may select fallback.

  The protected publisher computes `request_sha256`, samples `GET /repos/<owner>/<repo>/environments/production`
  (requiring `can_admins_bypass == false` and compliant AD-18 protection on that sampled environment
  response), and authenticates the same Release run's `production` deployment reviews using GitHub's
  `GET /actions/runs/RUN_ID/approvals` response (requiring `run_attempt == 1` per AD-18). The
  exact approval comment is
  `hexalith-attestation-fallback-v1:<request_sha256>:<release_run.run_id>:<release_run.run_attempt>`.
  The final authorization's `release_run` must byte-match the safe-integer coordinates parsed from that
  comment and the authenticated current run/attempt. It projects every
  response row with lower-case state `approved`, that exact comment, and one `environments[*]` entry
  whose positive safe-integer `id` and `name == "production"` match the separately sampled
  `GET /environments/production` object (GitHub's `/approvals` rows do not carry `can_admins_bypass`,
  which is asserted on the sampled environment object). Byte-identical projected rows are collapsed;
  their `{login, user_id}` approvers are unique and sorted ordinally by `(login.lower(), login,
  user_id)`, and every login (matched via `login.lower()`) must occur in the active policy's
  `release_owner_logins`. When `len(release_owner_logins) >= 2`, at least one qualifying approver must
  be distinct (case-insensitively) from `requested_by`, `dispatching_actor`, and `triggering_actor`.
  Zero qualifying approvers, any unequal duplicate for one user, any other environment in a qualifying
  row, or unavailable API data fails closed. The API supplies no approval timestamp, so none is
  invented; `observed_at` is derived strictly from the live GitHub API HTTP `Date` response header
  (never from runner clock or `run.created_at`; missing/unparseable `Date` fails closed) and must
  satisfy `created_at <= observed_at <= expires_at` (blocking future-dated requests, runner clock skew,
  and approvals granted after the 24-hour window during pending deployment waits).

  Pinned owner code then creates the AD-5 canonical
  `hexalith.attestation-fallback-authorization.v3` record exactly
  `{schema, request, request_sha256, release_run, approval}`. `request` is the byte-exact decoded v1
  object; `release_run` is `{repository, workflow_path, run_id, run_attempt}` for this run; and
  `approval` is exactly `{environment_id, environment_name, state, comment, approvers, observed_at}`
  with the authenticated values above. This binds authorization to one Release run/attempt without
  changing `main`; a retry needs a new request and deployment approval. The raw canonical v3 record is
  copied byte-for-byte to `attestation-fallback-authorization.json`; its SHA-256 and path are bound in
  AD-15/AD-17 and the raw file is a mandatory durable asset for an approved fallback. Every
  classification recomputes all bindings and fails closed on inequality, expiry, absence, or a
  non-unsupported policy; no workflow step may invent, default, rebind, or refresh the request or API
  approval. Fixtures prove graph/policy/workflow drift, expiry, current supported capability, and
  ordinary operational errors invalidate fallback; an attempt-1 qualifying row plus an attempt-2
  generic or attempt-1 comment must not authorize attempt 2.
  Collection, semantic diagnostics, preparation, sealing, verification, fallback invalidation,
  fixtures, and Governance pins change atomically. In `split-publication-v1`, builder checks are early
  denial only and never authorize: after authenticating the builder artifact, the candidate-free
  protected publisher uses pinned owner-controlled code to obtain and verify the required provenance
  attestation (or validate the authenticated run-bound approved-unsupported fallback), prepare and seal manifest v4,
  perform offline and live verification, classify, and require `publish_authorized=true`. Attestation
  minting over already-authenticated package digests is the only permitted external side effect before
  that result: it is evidence registration, not package/Release publication, cannot mutate the
  candidate bytes or create a tag, Release, asset, or NuGet version, and cannot itself authorize.
  Parent/source wording must adopt this narrow distinction before integration. Any failure yields
  blocked/invalid evidence and `publish_authorized=false` before publication; post-publication
  verification never authorizes after the fact. Every step receives the same explicit 40-hex root
  commit; `local` never yields a governed manifest.

### AD-10 — `[ADOPTED]` acquisition is isolated from collection

- **Binds:** CI graph collection and live release verification.
- **Prevents:** collectors silently depending on ambient object stores or mutating shared checkouts.
- **Rule:** the collector is offline and object-only. CI may acquire exact objects only from the
  explicit root repository and policy-declared identities (remote URLs reconstructed from canonical
  identity, never from candidate text) into isolated temporary bare stores, prepares identity-to-store
  maps for base and candidate including removed-base edges, and passes those maps to collection.
  Acquired objects are trusted by object ID (content address), never by transport; TLS to
  `github.com` is availability, not integrity. Acquisition runs isolated from ambient runner Git
  configuration (`GIT_CONFIG_NOSYSTEM=1`, `GIT_CONFIG_GLOBAL=/dev/null`, `-c core.hooksPath=/dev/null`,
  `-c core.fsmonitor=false`), enforces object/collision verification (`-c transfer.fsckObjects=true`,
  `-c fetch.fsckObjects=true`), restricts protocols (`-c protocol.allow=never`,
  `-c protocol.https.allow=always`), disables HTTP redirects (`-c http.followRedirects=false`),
  forbids `http.sslVerify=false` and credential helpers, uses fresh per-identity bare stores with no
  `alternates`, and passes `--` end-of-options separators on every Git CLI call. It never initializes
  nested submodules or moves a shared checkout; missing objects after bounded acquisition fail closed.

### AD-11 — `[ADOPTED]` GOV-1 is governance-only

- **Binds:** all GOV-1 implementation tasks and completion evidence.
- **Prevents:** dependency provenance work absorbing runtime, API, packaging, or UX scope.
- **Rule:** GOV-1 changes no runtime/public API behavior, generated output, package inventory,
  dependency versions, or UX. Governed release eligibility is gated by GOV-1 independently of any
  story promotion.

### AD-12 — `[ADOPTED]` one versioned trust and semantic policy

- **Binds:** identity resolution, semantic profiles, affected-module commands, evaluator trust, limits, and release fingerprints.
- **Prevents:** candidate `.gitmodules`, C# tests, Python code, and workflows independently defining trust or compatibility.
- **Rule:** FrontComposer-owned `eng/dependency-graph-policy.json` (`hexalith.dependency-graph-policy.v1`)
  is the sole declarative policy for trusted identities, owner semantic profiles, the module build
  registry, optional `consumer_source_projections` and `consumer_projection_transition`, `resource_limits`, `evaluator_authorizations`, `release_owner_logins`, and
  `attestation_capability`. The last two fields are target controls pending implementation and prior-base activation. Candidate `.gitmodules`, workflows and action metadata supply data only. The active policy owns the rows.

  **Activation.** For a PR the active policy is read from `event_base`; for a push, from the non-zero
  `github.event.before`; at release, from the handoff `dependency_policy.commit`, which must equal
  `revisions.base`. For `post_release` (`release-evidence.yml`) and `incident_recovery`
  (`release-incident-preservation.yml`), the active policy authorizing their own stage closure (and
  supplying `release_owner_logins` when no authenticated `ci_handoff` exists, such as
  `deferred-no-ci-handoff` or `missing-artifact`) is read from the first-parent commit of their
  authenticated `main` workflow run head (`head_sha^1`, preserving prior-base activation, enforced by
  merge-commits-only `allowed_merge_methods: ["merge"]` on `main` so a single PR cannot rebase-merge
  both a policy commit and its activating workflow commit; push-triggered `.github/release-evidence-recovery.json`
  runs read `github.event.before`); whenever an
  authenticated `ci_handoff` is present, `ci_handoff.dependency_policy.commit` remains the sole active
  policy for validating the Release attempt's CI/Release closures, dependency graph, fallback
  authorization, and Release Owner approvals. Base and candidate graphs are evaluated with that one revision, and evidence
  records its repository, canonical path, 40-hex commit, raw SHA-256, and schema. A policy change
  cannot authorize itself: it becomes eligible only as the active base policy of a later change. A
  zero/unavailable `before` cannot select trust: the run may evaluate the candidate policy for
  full-affected diagnostics only, the gate fails, and the run is never release-eligible. Base-policy
  existence means a blob at the canonical path regardless of validity; a malformed active policy fails
  closed and recovery is a dated Architect + Release Owner decision, never a bootstrap. The PR gate
  rejects a candidate policy that fails the closed schema. The one-time v1 bootstrap was consumed when
  the first policy landed on 2026-07-19; no bootstrap mode is reachable.

  **Evaluator authorizations.** `evaluator_authorizations` is an object keyed by stage `ci`, `release`,
  `post_release`, and `incident_recovery`, each an array of closed policy rows
  `{stage, caller, reusable, actions, closure_digest}` sorted
  ordinally by `(caller.repository, caller.workflow_path, caller.blob_sha256, reusable_blob_key,
  closure_digest)` (where `reusable_blob_key` is `reusable.blob_sha256` when `reusable` is non-null
  and `""` when `reusable` is `null`). Within `ci`, `post_release`, and `incident_recovery`,
  `caller.blob_sha256` is unique; within `release`, `(caller.blob_sha256, reusable.blob_sha256)` is
  unique so a policy revision can pre-authorize a successor `release-publish.yml` blob alongside the
  current one even when `release.yml` is unchanged. In a policy row, `caller` is the **3-member policy-lookup
  projection** `{repository, workflow_path, blob_sha256}` (no `commit`) so a future local workflow blob
  can be approved before its commit exists; this is distinct from the **4-member AD-13 wire `caller`**
  `{repository, workflow_path, commit, blob_sha256}` carried in runtime handoff/ledger evidence.
  `reusable` is `{repository, workflow_path, commit, blob_sha256}` for `ci` and `release` and JSON
  `null` for `post_release` and `incident_recovery`, whose callers reach no reusable workflow; every
  action is `{repository, path, commit, blob_sha256}`, unique, and sorted ordinally by that tuple. A
  closure contains only sources reachable from the caller; adding an unreachable root is forbidden.
  External commits are literal lowercase 40-hex. `closure_digest` is SHA-256 over the AD-5 canonical
  bytes of the policy row's other four members (`{stage, caller, reusable, actions}` using the 3-member
  policy `caller`). To authorize a 4-member-caller AD-13 wire `evaluator` for a stage, project its
  `caller` down to `{repository, workflow_path, blob_sha256}` by dropping `caller.commit`: for `ci`,
  `post_release`, `incident_recovery`, and historical Builds-hosted `release` records, compute
  `closure_digest` over `{stage, caller, reusable, actions}` and require exactly one byte-identical row
  in `evaluator_authorizations[stage]`; for the FrontComposer same-repository `release` call
  (`reusable.repository == github.com/hexalith/hexalith.frontcomposer`,
  `reusable.workflow_path == .github/workflows/release-publish.yml`), where the wire evaluator binds
  `reusable.commit == candidate` while the active prior-base policy row may pre-authorize the identical
  publisher blob at an earlier reviewed `row.reusable.commit`, require exactly one row in
  `evaluator_authorizations.release` whose `stage`, 3-member `caller`, `reusable.{repository,
  workflow_path, blob_sha256}`, and `actions` all match and whose `closure_digest` equals SHA-256 over
  the AD-5 canonical bytes of that policy row's `{stage, caller, reusable, actions}` (with its reviewed
  `row.reusable.commit`), while runtime verification independently authenticates wire
  `caller.commit == reusable.commit == candidate` and both committed workflow blobs at `candidate`.
  The PR gate recomputes every added or changed row's closure from the exact
  caller/reusable/action blobs it names and fails closed on any `actions` or `closure_digest`
  difference, so a row is never trusted on its own word; the caller blob is located by
  `caller.blob_sha256` either at `caller.workflow_path` in the candidate commit or in a committed
  fixture file under `tests/ci-governance/fixtures/`, and a row whose caller blob is found in neither
  fails closed. For a FrontComposer same-repository `release` row, `row.reusable.commit` must be an
  already-merged ancestor of `revisions.base` (`event_base` on PR, non-zero `github.event.before` on
  push) whose committed `release-publish.yml` blob hashes to
  `row.reusable.blob_sha256` (no fixture fallback for `reusable`; a new `release-publish.yml` lands
  first on `main` without release eligibility, is then authorized in a policy-only commit citing that
  merged commit, and activates for subsequent candidates once that policy becomes the active base). A
  policy revision may pre-authorize a next closure. To close the rollout window before entering
  `production`, `release.yml` MUST execute a dedicated candidate-free pre-call job
  `verify-release-policy` (via pinned Builds actions, after `verify-source` authenticates `ci_handoff`
  and before `build-publication-candidate` / `release:` are eligible via `if:`) verifying that both
  `candidate:.github/workflows/release.yml` and `candidate:.github/workflows/release-publish.yml` match
  an authorized `evaluator_authorizations.release` row in `ci_handoff.dependency_policy.commit`,
  aborting before requesting `production` approval if either blob is unauthorized. Self-verification
  inside `release-publish.yml` is defense-in-depth against accidental drift, not a cryptographic
  boundary against a compromised `release-publish.yml` commit on `main`; Release Owners must inspect
  the exact workflow diff on `main` before approving `production` whenever `.github/workflows/release*.yml`
  changed since the prior release. Switching the caller requires the earlier policy to be active. A closure absent from the active registry fails the push gate, release, or
  verification; it is never a soft deferral. A `post_release` or `incident_recovery` evaluator executes
  only commands whose complete text is in its pre-authorized caller blob and pinned actions in its exact closure. It never
  checks out an ambient default branch or the released candidate and never imports or invokes a
  repository helper outside that closure; helper logic must be bundled into a literal-commit action.
  The protected publisher, `post_release`, and `incident_recovery` closures may issue data-only requests only to the
  contract-named GitHub API, the GitHub/Sigstore endpoints used by the pinned attestation action, and
  NuGet endpoints. Authenticated GitHub Actions artifact downloads and GitHub Release asset downloads
  may follow exactly one HTTP 302 `Location` supplied by GitHub to an HTTPS URL on an explicit
  GitHub/Azure artifact or Release-asset storage hostname allowlist (`*.blob.core.windows.net`,
  `objects.githubusercontent.com`, `release-assets.githubusercontent.com`,
  `pipelinesghub*.actions.githubusercontent.com` / `*.actions.githubusercontent.com`) with
  no userinfo, no non-default port, no IP literals, and no private/loopback/link-local resolution. The
  client strips GitHub authorization, cookies, and all caller-supplied headers before that one data-only
  GET, follows no further redirect, never logs the signed query, and enforces AD-7's streaming hard
  stop; redirect bytes remain untrusted data and are authenticated by run/artifact or asset coordinate
  plus digest. No other redirect target is permitted. GitHub runner resolution of a closure-listed action whose `uses:` is a literal
  lowercase 40-hex commit is the sole permitted executable acquisition and is accepted as GitHub
  platform delivery of the already-authorized blob closure. Neither workflow steps nor that action may
  otherwise download or execute a script, action, installer, package, plugin, redirect target,
  configuration, or generated command at runtime;
  package managers and install/bootstrap commands are forbidden. Executable logic must already be in
  a literal-commit source in the computed closure and may use only the GitHub-hosted runner's declared
  platform runtimes (including Python `3.12.3` on `ubuntu-24.04`). Governance fixtures include `curl|sh` equivalents, child-process downloads,
  package-manager install, dynamic imports, and redirected executable content.

  **Bindings.** Both `RELEASE_DEFINITION_FILES` and `FALLBACK_INVALIDATION_FILES` are **explicit
  closed sets** owned by `eng/release_evidence.py` and pinned by a Governance fixture (brownfield
  `eng/release_evidence.py` at `3534155e` does not yet include `.github/workflows/release-publish.yml`
  in `FALLBACK_INVALIDATION_FILES` or `eng/publication_candidate.py` in either list; tracked as
  `NC-38`):
  - `FALLBACK_INVALIDATION_FILES` is exactly `{.github/workflows/ci.yml, .github/workflows/release.yml,
    .github/workflows/release-publish.yml, .releaserc.json, eng/dependency-graph-policy.json,
    eng/dependency_graph.py, eng/dependency_handoff.py, eng/publication_candidate.py,
    eng/release_contract.py, eng/release_prepublish.py, eng/semantic-release-plan.mjs,
    eng/workflow_source_closure.py, eng/release-package-inventory.json, tools/release-packages.json,
    package.json, package-lock.json, Directory.Build.props, Directory.Build.targets, deps.nuget.props}`.
  - `RELEASE_DEFINITION_FILES` is exactly `FALLBACK_INVALIDATION_FILES` plus
    `{Directory.Packages.props, references/Hexalith.Builds/Props/Directory.Packages.props}` (omitted
    from fallback invalidation so routine Dependabot bumps do not invalidate an approved fallback).
  Post-publication sources are
  deliberately outside both publication/fallback lists because they never authorize product publication
  (AD-9), but their caller and every executable byte are inside the separately authorized
  `post_release` or `incident_recovery` closure; ambient `release-evidence.yml`,
  `release-incident-preservation.yml`, or `eng/release_disposition.py` bytes are not
  executable trust. The fallback request is an authenticated Release `workflow_dispatch` input, never
  a repository variable or pull-request input, and gains authority only from the exact AD-9 deployment
  review for that run; deny-only Builds gates read from repository variables
  (`HEXALITH_RELEASE_PUBLISH_ENABLED`) cannot authorize, and their value at publication is recorded by
  the Release run in the AD-15 handoff and copied to the ledger record. Policy changes require
  Governance fixtures and review. Candidate-controlled evaluator/build code is confined to the
  secretless AD-19 builder; publication and ledger decisions execute only authorized owner code.

### AD-12a — `[ADOPTED 2026-10-28]` bounded consumer source projections

- **Binds:** the Platform source projection, FrontComposer AppHost consumer, graph collector and affected-build materializer.
- **Prevents:** an inventory-only repository or an unsealed helper file becoming executable through an umbrella dependency.
- **Rule:** apply the closed Story 13.6 projection below. The active policy binds the owner, consumer configuration, selected sources and root selectors. All publication gates continue to apply.
- **Raw inventory (AD-1/AD-4/AD-5):** retain every raw v1 depth-one/depth-two edge, including
  self/back-references, its identity/order and canonical digest. The v1 envelope/member sets do not
  change. A projection is additional consumer evidence, never an omitted edge or repository trust.
- **Closed policy:** optional `consumer_source_projections` maps an already-trusted owner identity to
  exactly `{owner_commit, gitmodules_sha256, inventory_sha256, inventory_only_identities, source_files,
  consumer_repository, consumer_project, source_root_property, compile_links, builds_commit,
  builds_project, root_selectors_sha256, consumer_configuration_sha256}`. Commits and SHA-256 values
  follow AD-5. `source_files` is a closed JSON object `{relative_path: raw_blob_sha256}` of exactly two
  normalized C# source files and `compile_links` is a closed JSON object `{relative_path: msbuild_link}`
  with the identical two keys. `inventory_sha256` is the AD-5 canonical SHA-256 of the path-sorted array
  of 6-member raw depth-2 edge objects `{owner_repository, owner_commit, path, repository, commit, depth}`
  read from the owner commit (`_owner_edges`); `root_selectors_sha256` is the AD-5 canonical SHA-256 of
  the path-sorted array of 3-member objects `[{path, repository, commit}]` across all depth-1 root edges;
  and `consumer_configuration_sha256` is the AD-5 canonical SHA-256 of the closed `{relative_path:
  raw_blob_sha256}` map across every committed `.csproj`, `.props`, `.targets`, `.proj`, `.slnx`,
  `.user`, `.rsp`, `global.json`, and case-insensitive `nuget.config` file in the consumer root commit.
  Inventory-only identities are normalized, unique, sorted and disjoint from global trust. The owner
  must remain `evidence-only` in `module_build_registry`; a buildable whole-owner row fails closed.
- **Direction of a Platform upgrade (November 21).** Architecture and Release review one optional
  `consumer_projection_transition` with exactly `{owner_repository, to, profiles}`. The active
  projection for that owner is the old endpoint. `to` is another complete projection for the same
  consumer differing from the active projection in at least one of `(owner_commit,
  root_selectors_sha256, consumer_configuration_sha256)` (ratifying `eng/dependency_graph.py` so
  Platform-pin, Builds-selector, and consumer-config transitions all work uniformly). `profiles` is a
  strict key-by-key overlay of complete closed profile objects over existing keys in top-level
  `profiles` (unknown keys fail closed; omitted existing keys retain their base definitions; `{}` retains
  all existing catalog checks). Select the entire endpoint from each committed root, including the Builds
  source, inventory, canonical files, selector digest and consumer configuration. Evaluate each graph
  under its endpoint's semantic checks. Record the transition in a policy-only change at the old
  selection. The next selector change may move from old to new under that prior policy. Both selections
  admit ordinary same-endpoint changes. Retire the transition in a policy-only change at the new
  selection; any non-retirement PR whose `base` is already at `to` while `consumer_projection_transition`
  remains present fails closed so transitions cannot linger indefinitely. Reject reverse moves, a third
  pin, mixed endpoints and self-authorization. The separate recovery decision for a base that already
  fails its policy remains with Architecture and Release.
- **Identity resolution (AD-3):** only the exact active-policy owner identity/commit, committed
  `.gitmodules` hash, complete raw inventory digest and two canonical source hashes permit recording
  its declared inventory-only identities. They remain globally untrusted: no local resolution,
  acquisition, source materialization or execution. Unknown identities in every other context fail.
  Paths identify graph/consumption data; they never grant repository identity authority.
- **Objects and catalogs (AD-2/AD-6/AD-10):** collection is offline and reads exact Git objects.
  Every raw Builds edge retains its real catalog digest, including a nested selector not consumed by
  the helper. Missing trusted historical metadata still fails closed. Existing trusted exact-object
  metadata acquisition remains allowed under AD-10; no inventory-only identity may be acquired.
  Actual helper source binds the separately selected root Builds revision/project, never an umbrella's
  historical nested Builds selector. No nested submodule initialization is introduced.
- **Consumer closure:** bind the explicit root consumer identity/commit, every root source selector,
  and committed root MSBuild configuration (`.csproj`, `.props`, `.targets`, `.proj`, `.slnx`, automatic `.user` imports, and `.rsp` response inputs), plus tracked SDK/restore configuration (`global.json` and NuGet configuration filename variants). Seal
  canonical path-to-blob-SHA-256 configuration and `{path, repository, commit}` root selectors under
  AD-5; root owner-commit metadata is excluded from the latter because the report binds that commit
  separately. Configuration/selector drift, additional or indirect Compile/ProjectReference
  consumption, missing/duplicate canonical Compile links or the root tooling reference fails closed.
  Validation reads objects and never executes candidate MSBuild to discover authority. AD-7 file,
  blob and aggregate limits apply. Only the exact two checked Compile blobs may be materialized into
  the isolated consumer; no whole umbrella tree or nested source is materialized.
- **Authenticated consumer evidence:** `hexalith.consumer-source-projection.v1` is exactly
  `{schema, owner_repository, owner_commit, consumer_repository, consumer_commit, consumer_project,
  source_files, root_builds_commit, inventory_sha256, root_selectors_sha256,
  consumer_configuration_sha256, projection_digest}`. The digest covers AD-5 canonical bytes of all
  other members. The semantic result includes these reports under `consumer_source_projections`
  only when a projection is selected. Recompute supplied depth-two inventory and nested catalog
  evidence against actual committed owner edges before accepting any report or executing an affected
  build; a structurally valid rehashed envelope is insufficient. Every live CI handoff/release
  consumer uses the same enforcing collector. Private raw collection is diagnostic data only.
- **Delayed activation (AD-12):** the projection, both semantic expectation edits and all collection,
  consumer-validation, acquisition and affected-build behavior use one active base/before policy.
  Candidate-only rows cannot authorize themselves. A missing/zero base cannot authorize projection
  acquisition or execution. Explicit local/working-policy diagnostics and pre-activation committed
  roots remain non-authorizing; no commit, release eligibility or runtime equivalence is fabricated.

  Before any selected-owner/older-root skip, authenticate supplied root depth-one rows against the
  actual committed root `.gitmodules`/gitlinks and authenticate raw root Builds catalog bytes/digest.
  A rehashed omitted owner or forged selector cannot suppress this gate. A legitimate older root
  without the projection owner retains its authenticated raw inventory and receives no projection authority. Updating working checkouts supplies no release evidence. The November 21 [parent architecture](../architecture-frontcomposer/architecture-frontcomposer.md) distinguishes the committed selectors, their policy seal and the working revisions.

### AD-13 — `[ADOPTED]` release consumes the exact CI-tested revision

- **Binds:** `release.yml` dispatch and authentication, the reusable release workflow, the CI handoff, and release evidence.
- **Prevents:** a successful CI run for one commit authorizing checkout or publication from another revision, or a mutable workflow source entering the evaluator chain.
- **Rule:** publication is operator-initiated `workflow_dispatch` on `refs/heads/main` only. The
  dispatched `github.sha` must be lowercase 40-hex, must equal the live `main` ref re-read through the
  API, and must be the head of exactly one completed successful push run of
  `.github/workflows/ci.yml` on `main`, selected through read-only Actions APIs inside the
  **candidate-free** `verify-source` job of `release.yml` (no FrontComposer checkout; executes only
  closure-pinned `Hexalith.Builds` actions, matching `eng/release_contract.py select-ci` semantics). Selection filters to completed successful runs before
  applying uniqueness: prior failed/cancelled attempts neither authorize nor create ambiguity, while
  two successful reruns fail closed. Missing, duplicate-success, paginated, truncated, or malformed
  responses fail before any protected job. `select-ci` applies the same predicate to
  `.github/workflows/quality.yml` and records its exact authenticated projection as `quality_run`;
  that run is a **deny-only precondition outside every trust structure** (no registry
  stage, neither fingerprint list, not in the AD-18 assertion surface), so it may reference mutable
  actions because it can only block. Every trust-bearing Governance assertion this spine names (AD-12
  list membership and closure recomputation, AD-17 shape, AD-18 static assertions) executes inside the
  `dependency-governance` job of `ci.yml`, which is in the authorized closure; a Governance lane
  outside that job is defense in depth and proves nothing for release eligibility. Release then downloads the CI run's `dependency-release-handoff-<run_id>-<run_attempt>`
  artifact (exactly one match, zip archive, recorded `run.run_id`/`run_attempt` equal to the
  authenticated coordinates), verifies it offline and live (`verify-ci --live`), and requires its
  recorded candidate to equal the dispatched SHA. That authenticated handoff candidate is the sole
  release-candidate authority: every checkout, preparation, seal, live verify, fallback, and
  publication step consumes it, and no tag, ambient checkout, default-branch value, or later run head
  may replace it. `main` is re-validated before protected credentials. The
  `hexalith.dependency-release-source.v1` proof CI also emits is a diagnostic only; it is never
  release-eligible. In the AD-19 target, `release.yml` binds the exact candidate to the read-only builder. The protected FrontComposer publisher receives candidate output only through the authenticated run-bound artifact.

  **Handoff.** The artifact contains exactly one duplicate-member-free `dependency-release-handoff.json`
  with `{schema, run, revisions, evaluator, dependency_policy, dependency_graph}`: `schema` is
  `hexalith.dependency-release-handoff.v1`; `run` is
  `{repository, workflow_path, run_id, run_attempt, event, branch, candidate}` with literal event
  `push`, branch `main`, and integer run coordinates >= 1; `revisions` is `{base, candidate, merge_base}`
  with `merge_base` null for push evidence; `dependency_policy.commit` equals `revisions.base` exactly,
  not merely a commit carrying an identical blob; policy and graph use the closed AD-14/AD-5 shapes.

  **Wire evaluator shape vs. policy-lookup projection.** Every runtime handoff and ledger `evaluator`
  (CI, Release, `post_release`, and `incident_recovery`, matching `eng/dependency_handoff.py`'s wire
  `caller`/`definition_digest` contract, extended under G-8 for `reusable: null`, `incident_recovery`,
  and same-repository `release` lookup) is the
  closed 4-member object `{caller, reusable, actions, definition_digest}` where:
  - `caller` is the **4-member wire caller** `{repository, workflow_path, commit, blob_sha256}` — NOT
    the 3-member AD-12 policy-lookup projection. For `ci` and `release`, `caller.commit` must equal the
    authenticated `candidate` commit and `caller.blob_sha256` must equal the committed Git blob SHA-256
    at `candidate:caller.workflow_path`; for `post_release` and `incident_recovery`, `caller.commit` is
    the exact authenticated commit running that verifier or recovery workflow and `caller.blob_sha256`
    is its committed blob SHA-256 there.
  - `reusable` is `{repository, workflow_path, commit, blob_sha256}` for `ci` (pinned Builds
    `domain-ci.yml` commit) and `release` (FrontComposer `.github/workflows/release-publish.yml` with
    `reusable.commit == candidate` and `reusable.blob_sha256` equal to its committed blob at
    `candidate`; historical Builds-hosted Release records retain their pinned Builds commit), and JSON
    `null` for `post_release` and `incident_recovery`.
  - `actions` is the ordinally sorted unique array of `{repository, path, commit, blob_sha256}` items.
  - `definition_digest` is SHA-256 over the AD-5 canonical bytes of `{caller, reusable, actions}` using
    the **4-member wire `caller`** (so `caller.commit` enters `definition_digest`, whereas AD-12 policy
    lookup strips `caller.commit` to the 3-member projection `{repository, workflow_path, blob_sha256}`
    and matches the policy row's `closure_digest` per AD-12). Release recomputes `definition_digest` and
    the raw handoff SHA-256 and binds the raw handoff SHA-256 into AD-17 (`ci.evidence_sha256`),
    transitively binding the CI `evaluator.definition_digest`.

  **Evaluator wire vs. policy-lookup golden vectors (mandatory shared fixture).** A shared CI/Release
  fixture pins exact 4-member wire shapes, candidate commit equality, 3-member policy projections, and
  both digests:
  - *CI vector:* with candidate commit `"1"*40`, `caller = {repository:"github.com/hexalith/hexalith.frontcomposer", workflow_path:".github/workflows/ci.yml", commit:"1"*40, blob_sha256:"a"*64}`, `reusable = {repository:"github.com/hexalith/hexalith.builds", workflow_path:".github/workflows/domain-ci.yml", commit:"2"*40, blob_sha256:"b"*64}`, and `actions = [{repository:"github.com/actions/checkout", path:"action.yml", commit:"3"*40, blob_sha256:"c"*64}]`, wire `definition_digest` (4-member `caller`) is `f4a568e1aca329bd82a8dae447ec8c46d994df07014f9a4cb65b532579f50815` while the matched `ci` policy row `closure_digest` (3-member `caller`, `stage:"ci"`) is `5efc337aedd2537979f1ed64ac796313422ff4fa08db4c2e507542cae42aa5c5`.
  - *Release same-repository vector:* with candidate `"1"*40`, wire `caller` at `release.yml` (`commit:"1"*40`, `blob_sha256:"e"*64`), wire `reusable` at FrontComposer `release-publish.yml` (`commit:"1"*40`, `blob_sha256:"d"*64`), and `actions = [{repository:"github.com/hexalith/hexalith.builds", path:"Github/publish-domain-release/action.yml", commit:"5"*40, blob_sha256:"f"*64}]`, wire `definition_digest` is `24dce1edb7edfe7b46b9514cff6fb8da92765a5d49f2b369c0cc8d3876006d54`; the matched prior-base `release` policy row carries the 3-member `caller` (no `commit`) and the prior reviewed `reusable.commit:"4"*40` with identical `reusable.blob_sha256:"d"*64`, giving policy `closure_digest` `27503380e9efe9dfe026c409e190aa514256e04b8d2f58c2f2a468fd606365b5`.

  **Evaluator trust.** Match the CI and Release caller blobs at the candidate commit against the active policy rows for their stages. CI binds its literal Builds `domain-ci.yml` revision. FrontComposer Release binds `release.yml`, the same-repository `release-publish.yml` at the candidate, and the closure of every reachable action. Authenticate the actual called commit and blob under AD-12 before using that publisher. Missing rows or a changed blob fail closed. The CI and Release Builds pins can differ.

  The Release execution SHA equals every Builds implementation-action pin in the Release closure and any corresponding checkout/input. The FrontComposer publisher commit is the candidate. The Builds catalog gitlink is a separate selection. The November 16 caller used the local publisher to check out candidate code and run `Github/prepare-domain-release` with Semantic Release in `production` (NC-34). EXT-BUILDS-1 still needs acceptance of the exact actions revision for the candidate-free publisher. The [identity register](../prd-addendum-2026-09-08/prd-addendum-2026-09-08.md#2-dependency-governance-mechanism-moved-from-nfr-13--7--d-11) gives each identity and its evidence scope. Post-release and recovery use their respective active-policy-authorized
  `post_release` and `incident_recovery` action commits, which may advance after the historical Release; the ledger records
  that evaluator independently and never projects it as Release provenance or requires equality with
  historical `builds_execution_sha`. External executable `uses:` references must carry literal 40-hex commits. The local Release workflow call must resolve at the candidate to the authorized blob.

  **Static closure.** `eng/workflow_source_closure.py` computes the closure from exact Git blobs using
  a strict YAML 1.2 AST parser (rejecting duplicate keys, anchors, aliases, merge keys, custom tags,
  and flow-style job/step mappings rather than raw-text regex matching), following every literal
  job/step `uses:` in the caller, reusable workflows, and composite `action.yml`/`action.yaml`;
  conditions never remove sources. Job-level `container:`, `services:`, and custom `defaults.run.shell`
  are forbidden across all governed workflows and fail closed.
  - **Same-repository `release-publish.yml` resolution:** for a FrontComposer same-repository `release`
    call (`uses: ./.github/workflows/release-publish.yml`), during PR-gate/push policy-row validation
    (even when the caller blob is loaded from `tests/ci-governance/fixtures/`) resolve the local
    reusable blob from `(frontcomposer, row.reusable.commit, .github/workflows/release-publish.yml)`
    after verifying `row.reusable.commit` is an already-merged ancestor of `revisions.base` whose
    committed blob hashes to `row.reusable.blob_sha256`; at runtime resolve it from `candidate` and
    assert exact blob equality against `row.reusable.blob_sha256`. Local FrontComposer composite actions (`./...` other than
    `.github/workflows/release-publish.yml` and the bounded `.hexalith/builds-execution/` carve-out
    below) are forbidden in `release.yml`, `release-publish.yml`, `release-evidence.yml`, and
    `release-incident-preservation.yml`.
  - **`.hexalith/builds-execution/` carve-out:** forbidden inside protected/post-release/recovery
    workflows (`release-publish.yml`, `release-evidence.yml`, `release-incident-preservation.yml`),
    which must invoke pinned Builds actions exclusively via external literal-40-hex
    `uses: Hexalith/Hexalith.Builds/<action>@<40-hex>`. Where retained for `ci.yml` or the secretless
    builder in `release.yml`, a local `uses:` under `.hexalith/builds-execution/` resolves into
    `Hexalith.Builds` at the literal 40-hex `ref:` of the one AST-parsed `actions/checkout` step in the
    same blob whose `with.repository` is `Hexalith/Hexalith.Builds` and `with.path` is
    `.hexalith/builds-execution`; no `run:` step may precede that action usage, symlinks at `.hexalith`
    or `.hexalith/builds-execution` fail closed, and every other step targeting that path fails closed.
    In a Builds blob itself (`domain-ci.yml` or historical `domain-release.yml`), a local `uses:` under
    that prefix resolves to the same Builds commit as the enclosing blob with
    `ref: ${{ inputs.builds-execution-sha }}` verified equal to `reusable.commit` from the caller literal.
  A candidate checkout is allowed only in a stage authorized to execute it. For Builds-hosted CI the
  Builds checkout ref equals the row's `reusable.commit`. For FrontComposer Release every Builds
  implementation action equals `builds_execution_sha`. Post-release and recovery bind the commit of
  their own reachable actions. External references require literal 40-hex commits and repositories
  already named by the matching row; acquisition fetches only those commits into bounded isolated bare
  stores. JavaScript actions terminate at their exact repository commit, which fixes the committed
  bundle. Docker actions, expressions in `uses:`, ambiguous/missing metadata, unsupported `uses:` forms,
  and composite cycles fail closed. AD-7 caps apply. The FrontComposer publisher verifies its own actual
  commit and blob under AD-12 as defense-in-depth alongside the `release.yml` pre-call gate. General
  production-time closure recomputation is deferred (see Deferred).

### AD-14 — `[ADOPTED]` manifest migration is one-way and fail-closed

- **Binds:** manifest producer, verifier, fixtures, fallback approvals, and historical evidence.
- **Prevents:** legacy evidence being silently upgraded, resealed, or treated as dependency-complete.
- **Rule:** the manifest lineage is `hexalith.release-evidence.v1` (legacy) → `v2` → `v3` → `v4`
  (AD-17). At `3534155e` (unchanged since `61dcd07f`) the release producer emits v3 and the release-to-verifier handoff uses v1. Under the G-8 cutover,
  `prepare-manifest` emits only v4, and `classify-release`, `seal-manifest`,
  `fallback-digest`, `verify-prepared`, and `publish` accept only it; v2/v3 acceptance is confined to
  `verify-manifest` and audit commands, so a v2/v3 manifest is never produced, resealed, or
  fallback-eligible for a new publication. Legacy manifests without the current members are parsed
  only by an explicit audit mode, are always non-publishable, and cannot satisfy fallback. Nothing is
  upgraded in place; historical ledger bytes remain unchanged. The `dependency_policy` projection is
  exactly `{schema, repository, path, commit, sha256}` with `path` `eng/dependency-graph-policy.json`
  and `schema` `hexalith.dependency-graph-policy.v1`. `seal` is exactly
  `{algorithm: "sha256", hash: <64-hex>, sealed_at: <canonical UTC timestamp>}`; `hash` is SHA-256 over the AD-5
  canonical bytes of every top-level member except `seal`, so every new member is sealed, and
  `sealed_at` is unsealed metadata, never a trust input. Fixtures migrate in the same atomic change as
  the schema.

### AD-15 — `[ADOPTED]` release-to-verifier handoff preserves the original candidate

- **Binds:** release completion/failure, `release-evidence.yml`, downloaded-asset verification, and the ledger.
- **Prevents:** the second `workflow_run` hop substituting its default-branch SHA or green-no-oping a released candidate.
- **Rule:** the candidate-free `emit-verification-handoff` job in `.github/workflows/release.yml`
  (no FrontComposer checkout; closure-pinned Builds actions only) uploads exactly one
  `release-verification-handoff-<run_id>-<run_attempt>` artifact under `if: always()` for every
  authenticated Release run. It contains exactly one of (a) `release-verification-handoff.json` plus
  the normative CI copy named `dependency-release-handoff.json`, or (b)
  `release-verification-handoff.deferred.json` only when no CI handoff was authenticated. An archive
  containing neither, both, duplicate normative names, or a CI copy whose raw SHA-256 differs from
  `ci_handoff.evidence_sha256` is `missing-artifact`, never a deferral (unless Priority 1
  `partial-publish-incident` applies); other files are non-normative.

  **Publisher-owned run-bound artifacts (surviving `workflow_call` failure) & anti-squatting.**
  Because GitHub Actions drops `workflow_call.outputs` whenever a called job concludes `failure` or
  `cancelled`, `release.yml`, `release-evidence.yml`, and `release-incident-preservation.yml` never
  rely on `workflow_call.outputs` for publisher failure or mutation state. Instead,
  `publish-publication-candidate` in `release-publish.yml` owns two run-bound Actions artifacts
  authenticated via Actions Artifact REST under AD-7 caps:
  1. `publication-started-<run_id>-<run_attempt>` containing closed duplicate-rejecting
     `publication-started.json` (`hexalith.publication-started.v1`, exactly `{schema, release_run,
     candidate, version, tag, started_at}` where `release_run` is the 4-member `{repository,
     workflow_path, run_id, run_attempt}` with literal `workflow_path: ".github/workflows/release.yml"`,
     `candidate` is 40-hex, and `started_at` is canonical UTC), uploaded by pinned publisher code
     **immediately before the first external GitHub Release or NuGet mutation** (only after
     `publish_authorized=true`, `NuGet/login`, and the pre-mutation collision recheck pass). Presence
     of this authenticated artifact from the Release run is the crash- and handoff-loss-surviving
     proof of `publication_started == true` for Priority 1 and `incident_recovery`.
  2. `release-publisher-evidence-<run_id>-<run_attempt>` uploaded in a terminal `if: always()` step
     whenever `publish-publication-candidate` executes on a runner, containing closed
     `publisher-result.json` (`hexalith.publisher-result.v1`, exactly `{schema, release_run,
     candidate, prepublication_denial, publication_started, published, github_release_id, manifest,
     attestation, assets}`, where `release_run` is the 4-member `{repository, workflow_path, run_id,
     run_attempt}` with literal `workflow_path: ".github/workflows/release.yml"`, `candidate` is
     authenticated 40-hex `github.sha`, `assets` is `[]` when unpublished, `manifest` is `null` unless
     final classification succeeded, `attestation` is `{status, bundle, fallback}` or `null`, and
     `prepublication_denial` is one of the 6 closed AD-15 denial strings or `null` for any non-enum
     failure) plus the exact publisher-produced `release-evidence.json` and
     `provenance-attestation.json` / `attestation-fallback-authorization.json` bytes whenever those
     steps completed. Both `emit-verification-handoff` and `release-evidence.yml` download and
     authenticate these two publisher artifacts via Actions Artifact REST.
  3. **Run-scoped artifact squatting defense:** because `build-publication-candidate` executes
     untrusted candidate code in the same workflow run before `publish-publication-candidate` and
     `emit-verification-handoff`, both `publish-publication-candidate` and `emit-verification-handoff`
     MUST query `GET /repos/<owner>/<repo>/actions/runs/<run_id>/artifacts` before uploading and fail
     closed if any target artifact name (`publication-started-*`, `release-publisher-evidence-*`,
     `release-verification-handoff-*`) or any unexpected artifact name already exists. Post-release
     `release-evidence.yml` MUST additionally verify that `emit-verification-handoff` concluded
     `success`, that each publisher artifact-upload step concluded `success` when present, that the
     run's full artifact list is a closed subset of `{publication-candidate-*, publication-started-*,
     release-publisher-evidence-*, release-verification-handoff-*}`, and that every artifact's
     `created_at >= producing_job.started_at` (failing closed as `missing-artifact` / `non-compliant`
     on any pre-squatted or extra artifact, unless Priority 1 applies).

  **Deferred sentinel (`release-verification-handoff.deferred.json`).** Under G-8 (migrating the legacy
  three-field `{ok, deferred, error}` emitter in `.github/workflows/release.yml` alongside handoff v3),
  the deferred sentinel is closed, duplicate-member-free schema
  `hexalith.release-verification-handoff-deferred.v1`, exactly
  `{schema, release_run, deferred, reason, candidate, publish_gate_variable, publication_started, error}`:
  - `schema`: literal `"hexalith.release-verification-handoff-deferred.v1"`.
  - `release_run`: the exact AD-15 projection
    `{repository, workflow_path, run_id, run_attempt, job_results, conclusion}` where `repository` is
    `"github.com/hexalith/hexalith.frontcomposer"`, `workflow_path` is `".github/workflows/release.yml"`,
    `run_id` and `run_attempt` are positive safe integers matching the authenticated GitHub Actions
    Release API run/attempt and the containing `release-verification-handoff-<run_id>-<run_attempt>`
    artifact name, `job_results` is the closed direct-needs map (authenticated against the active-policy-authorized
    `release.yml` caller topology on `refs/heads/main`; for an off-`main` deferred dispatch where reading
    the branch workflow blob is forbidden, Jobs API authentication verifies zero publication-capable jobs
    ran and that the aggregate 3-state `conclusion` agrees with the completed Jobs API entries rather than
    requiring 1:1 YAML-key-to-display-name string equality), and `conclusion` is the deterministic AD-15
    three-state projection.
  - `deferred`: literal JSON boolean `true`.
  - `reason`: literal `"ci-handoff-not-authenticated"`.
  - `candidate`: the exact lowercase 40-hex commit matching the authenticated Release API `head_sha`
    (never the all-zero OID) whenever the Release API `head_sha` is a valid non-zero 40-hex commit;
    JSON `null` is permitted **only** when the authenticated Release API `head_sha` itself is absent or
    malformed (an emitter must read `github.sha`, never omit `candidate` because an upstream job output
    is empty). The verifier copies this exact authenticated value into `ledger.candidate`.
  - `publish_gate_variable`: literal Release-run value of `HEXALITH_RELEASE_PUBLISH_ENABLED` as a
    nonempty JSON string (for example `"true"` or `"false"`) or JSON `null` when unset — never a JSON
    boolean.
  - `publication_started`: literal JSON boolean `false` (any `true` value or observed external
    publication evidence routes to Priority 1 `partial-publish-incident`, never deferral).
  - `error`: nonempty ASCII diagnostic string of at most 512 bytes (diagnostic text only, never parsed
    for control flow).

  To accept `deferred-no-ci-handoff`, the post-release verifier must additionally authenticate through
  read-only GitHub Actions APIs that (1) `release-verification-handoff.deferred.json` is the sole
  normative archive member, (2) every `release_run` coordinate and `candidate` match the authenticated
  Release run (`candidate: null` rejected whenever Release API `head_sha` is a valid non-zero 40-hex
  commit), (3) `verify-source` did not succeed AND read-only Actions API confirms no valid push
  `ci.yml` handoff exists for `candidate` on `main` (so a `verify-release-policy` rollout-window
  rejection after CI authentication always emits `release-verification-handoff.v3` and routes to
  Priority 5 `non-compliant`, never `deferred-no-ci-handoff`), the protected publisher never entered
  `production`, and if the run approvals API succeeded it observed
  zero `production` approvals (`review_state != "unexpected-approval"`), and (4) no external GitHub
  Release or NuGet publication evidence exists. Any malformed JSON, duplicate/missing/unknown member,
  invalid literal/type/bound, coordinate mismatch, or authenticated run evidence showing that CI
  authentication succeeded or the publisher ran fails closed as **`missing-artifact`**
  (`incident: {kind: "missing-artifact", phase: "handoff"}`), unless Priority 1
  `partial-publish-incident` applies. A structurally valid, coordinate-matched deferred sentinel whose
  sole disqualification from `deferred-no-ci-handoff` is an observed `production` deployment approval
  (`review_state: "unexpected-approval"`) does not trigger Priority 3 `missing-artifact`; it routes
  deterministically to Priority 5 **`non-compliant`** (`incident: {kind: "non-compliant", phase:
  "publisher"}`), unless Priority 1 `partial-publish-incident` applies.

  The duplicate-member-free handoff schema is `hexalith.release-verification-handoff.v3`, exactly
  `{schema, release_run, quality_run, ci_handoff, candidate, dependency_policy,
  publication_candidate, publication_started_artifact, publisher_evidence, release,
  prepublication_denial, manifest, attestation, assets, evaluator}`.
  `release_run` is
  `{repository, workflow_path, run_id, run_attempt, job_results, conclusion}`; `job_results` is the
  closed object keyed by the exact pinned YAML job IDs of `release.yml`'s direct dependencies of
  `emit-verification-handoff` (`verify-source`, `verify-release-policy`, `build-publication-candidate`,
  and reusable caller job `release`, mapped deterministically to their API display names),
  with values in `{success,failure,cancelled,skipped}`. Reject missing/unknown job IDs or values; project
  `failure` if any value is `failure`, otherwise `cancelled` if any is `cancelled`, otherwise `success`
  when every value is `success` or `skipped`. This projection is evidence, not API authentication.
  `publication_started_artifact` is a top-level member: JSON `null` when
  `publication-started-<run_id>-<run_attempt>` was not uploaded, or exactly `{artifact_name,
  artifact_id, archive_sha256}` (so a runner crash after `publication-started-*` upload and before
  `release-publisher-evidence-*` upload is cleanly representable without fabricating
  `publisher_evidence`). `publisher_evidence` is JSON `null` whenever
  `release-publisher-evidence-<run_id>-<run_attempt>` was not uploaded (including verified skip,
  human `production` rejection/cancellation before runner entry, or mid-publish runner crash), or
  exactly `{artifact_name, artifact_id, run_id, run_attempt, archive_sha256, result_sha256}` binding
  `release-publisher-evidence-<run_id>-<run_attempt>` and its extracted `publisher-result.json`. If
  `GET /actions/runs/<run_id>/approvals` shows `state: "rejected"` (or runner-entry cancellation) with
  zero executed publisher steps and zero external mutations, `release-evidence.yml` classifies Priority
  5 `non-compliant` (`phase: "publisher"`, `review_state: "missing-approval"`, preserving the observed
  rejection in forensic logs) rather than Priority 3 `missing-artifact`.
  `quality_run` is JSON `null` strictly when `verify-source` authenticated `ci_handoff` but
  `.github/workflows/quality.yml` selection failed/remained pending (routing deterministically to
  Priority 5 `non-compliant`, `phase: "quality-authentication"`, rather than `deferred-no-ci-handoff`),
  or the AD-13 selected `{repository, workflow_path, run_id, run_attempt, event, branch,
  head_sha, conclusion}` with literal `push`, `main`, the handoff candidate, and `success`; it is carried
  here, authenticated post-release, and never re-selected. `ci_handoff` is
  `{repository, workflow_path, run_id, run_attempt, evidence_sha256}`; `candidate` is the AD-13
  candidate; and `dependency_policy` is the AD-14 projection copied from the CI handoff.

  `publication_candidate` is JSON `null` when the builder did not succeed or exactly
  `{artifact_name, artifact_id, run_id, run_attempt, archive_sha256, descriptor_sha256}` with positive
  integer coordinates, the current Release run/attempt, the exact run-bound artifact name, and strict
  64-hex digests. It is required after builder success, including the no-releasable case; a null value
  after builder success, or a non-null value whose builder did not succeed, is `missing-artifact`
  (unless Priority 1 `partial-publish-incident` applies). If the publisher enters `production` while
  `release_plan` is `null`, the verifier classifies Priority 1 `partial-publish-incident` if
  `publication_started=true`, external bytes exist, or external inspection is inconclusive, and
  otherwise Priority 5 `non-compliant` (phase `publisher`). `release` is exactly
  `{mode, version, tag, github_release_id, publication_started, published, publish_gate_variable}`;
  `mode` is `split-publication-v1`; `version` and `tag` are populated from the authenticated
  `descriptor.release_plan` whenever non-null and JSON `null` strictly when `release_plan` is `null`
  or unavailable (never omitted solely because `published == false`); `github_release_id` is a
  positive safe integer when a GitHub Release was created and JSON `null` otherwise; and
  `publish_gate_variable` is the literal Release-run value of
  `HEXALITH_RELEASE_PUBLISH_ENABLED` as a nonempty JSON string (for example `"true"` or `"false"`) or
  JSON `null` when unset — never a JSON boolean. `manifest` is JSON `null` before successful final classification
  or exactly `{schema, path, sha256, seal}` where `schema` is `hexalith.release-evidence.v4` and `seal`
  is the AD-14 `seal.hash` and `path` is `release-evidence.json`. `attestation` is JSON `null`
  before its protected-publisher step or exactly `{status, bundle, fallback}`. For
  `status: attested`, `bundle` is `{path, sha256}`, the bundle authenticates every package digest, and
  `fallback` is null; for `status: approved-unsupported`, `bundle` is null and `fallback` is
  `{path, sha256}` for the raw AD-9 v3 authorization record. No other combination is valid; the only
  non-null bundle path is `provenance-attestation.json` and the only non-null fallback path is
  `attestation-fallback-authorization.json`. `prepublication_denial` is JSON
  `null` except for `rejected-before-publication`, where it is
  exactly one of `{builder-failed, attestation-unavailable, fallback-not-authorized,
  manifest-invalid, live-verification-failed, classification-blocked}` and agrees with authenticated
  job results and the authenticated `release-publisher-evidence-*` `publisher-result.json` artifact.
  `assets` are GitHub Release assets `{name, sha256, size}`, ASCII case-insensitively unique by name
  and sorted ordinally by name. Each is
  either a byte-identical AD-19 descriptor file mapped by its `asset_name`, the exact raw
  publication-candidate archive/descriptor/CI handoff, or the exact publisher-produced final manifest,
  attestation bundle, or raw fallback authorization bound above; every AD-19 authorized release asset appears once and no other
  asset is
  allowed. Package and symbol asset hashes therefore remain the authenticated builder hashes, and
  each asset SHA-256 must equal the GitHub asset digest when present. `evaluator` is exactly the AD-13
  Release evaluator shape. Unavailable fields are JSON `null`; unpublished attempts have an empty
  asset array.

  **Attempt classifier.** A governed attempt is an authenticated AD-13 operator Release run
  (`run_attempt == 1`; any `run_attempt > 1` re-run is ineligible for non-incident dispositions per
  AD-18) that obtained the CI handoff and whose caller blob matches the active `release` evaluator for
  the exact AD-19 FrontComposer workflow/action closure. Pin the exact closed YAML job IDs and Jobs API
  display names in the authorized workflow definitions (and forbid custom YAML `name:` overrides — `name:`
  must be omitted or byte-equal to the job ID — on every job below except `build-publication-candidate`,
  enforced by Governance static assertions): in `release.yml`, candidate-free `verify-source` (CI/Quality
  auth), candidate-free `verify-release-policy` (AD-12 pre-call `release.yml` + `release-publish.yml`
  blob check), direct builder `build-publication-candidate` with explicit YAML
  `name: release / build-publication-candidate`, reusable caller job `release` (`uses:
  ./.github/workflows/release-publish.yml`), and candidate-free `emit-verification-handoff`; in
  `release-publish.yml`, single job `publish-publication-candidate` (synthesized by GitHub Actions as
  API name `release / publish-publication-candidate`); and in `release-evidence.yml`, single job
  `verify-published-release`. Authenticate exactly one builder (`release /
  build-publication-candidate`) and one publisher (`release / publish-publication-candidate`). Because
  GitHub Actions' `GET /actions/runs/<run_id>/attempts/<run_attempt>/jobs` may report a skipped reusable
  workflow call (`release:`) in any of three authenticated API shapes — (i) `release / publish-publication-candidate`
  with `conclusion: "skipped"`, (ii) caller-level `release` with `conclusion: "skipped"` (omitting
  inner jobs), or (iii) omitting both `release` and `release / publish-publication-candidate` from the
  jobs array entirely while the authenticated handoff/sentinel `release_run.job_results["release"]`
  records `"skipped"` and no other publication-capable job appears in the completed jobs
  array — all three authenticated shapes represent a **verified skipped publisher**
  (`publisher_conclusion == "skipped"`, never entered `production`). A missing or duplicate role
  outside those three verified caller-skip shapes, another publication-capable job, or a
  topology/handoff disagreement fails closed as
  `missing-artifact` (unless Priority 1 `partial-publish-incident` applies). The builder job never
  starts publication. With `publish_gate_variable == "true"` and a non-null release plan, pinned
  publisher code sets `publication_started=true` immediately before the first NuGet push or GitHub
  Release/tag/asset mutation; merely starting the protected job or minting its prerequisite attestation
  does not set it. `published` is true iff that marker exists and the authenticated publisher job
  concluded `success`. A skipped publisher requires both booleans false; a successful publisher with a
  release plan and `publish_gate_variable == "true"` requires both true; any non-`skipped` publisher
  that reports `publication_started=false` requires affirmative external GitHub/NuGet API confirmation
  that zero package/Release mutations occurred (inconclusive inspection triggers Priority 1
  `partial-publish-incident`). With any `publish_gate_variable != "true"` the publisher must be
  skipped, both booleans are false, and `prepublication_denial` is `null`; if the builder also
  concluded `success` or `skipped` (and all other checks pass) the disposition is `gate-frozen`,
  whereas if the builder concluded `failure` or `cancelled` under a non-`"true"` gate the disposition
  is Priority 5 `non-compliant` (phase `builder`). If the publisher nevertheless ran (did not conclude
  `skipped`) despite `publish_gate_variable != "true"` or `release_plan == null`, Priority 1 classifies
  `partial-publish-incident` whenever `publication_started=true`, external bytes exist, or external
  inspection is inconclusive, and otherwise Priority 5 classifies `non-compliant` (phase `publisher`).

  The post-release workflow authenticates the Release and quality run projections through read-only
  Actions APIs, downloads the named Release artifact (and `publication-started-*` /
  `release-publisher-evidence-*` whenever present), and independently authenticates/downloads the CI
  artifact at `ci_handoff.run_id/run_attempt`. Push-triggered recovery replay via
  `.github/release-evidence-recovery.json` is ratified as closed duplicate-rejecting schema
  `hexalith.release-evidence-recovery.v1`, exactly `{schema: "hexalith.release-evidence-recovery.v1",
  upstream_run_id, upstream_run_attempt, expected_head_sha, reason}` (matching brownfield
  `.github/release-evidence-recovery.json` and `.github/workflows/release-evidence.yml`; positive
  safe-integer run/attempt, 40-hex `expected_head_sha`, nonempty ASCII `reason`, single-purpose PR on
  `main` touching only that file, authenticating its own `post_release` closure against
  `github.event.before`). The independent CI
  member is authoritative: its raw SHA-256 equals both `ci_handoff.evidence_sha256` and the normative
  copy's hash. `release-evidence.yml` ALWAYS authenticates its own AD-12 `post_release` closure
  against `verification.run.head_sha^1` (or `github.event.before` on recovery push), independent of
  `ci_handoff.dependency_policy.commit`; it separately reloads `ci_handoff.dependency_policy.commit`
  to validate the historical Release attempt's CI/Release closures, dependency graph, fallback
  authorization, and Release Owner approvals, requires candidate/policy agreement even when
  preparation failed, and executes no ambient helper.
  It authenticates the publication-candidate artifact by Release run/attempt, name, ID, raw archive
  digest, descriptor digest, final manifest seal, attestation/fallback projection, and every descriptor
  file hash before inspecting any file as data. Its current evaluator pin may differ from a historical
  Release pin and is recorded only as
  post-release evidence. For every `publication_started` attempt, whether or not `published`, it
  inspects GitHub Release and NuGet for the planned version. Any missing, extra, or unequal published
  byte, tag, release ID, non-final draft, non-immutable successful Release, provenance
  attestation/fallback, repository signature, or
  candidate/policy/evaluator projection is an incident; post-release verification never authorizes.

  **Ledger.** `release-evidence.yml` uploads each authenticated machine observation in exactly one
  run-bound `release-ledger-record-<run_id>-<run_attempt>` artifact containing
  `release-ledger-record.json` (where `<run_id>` and `<run_attempt>` are the verification run's
  coordinates). `frontcomposer.release-ledger-record.v2` is duplicate-member-free and exactly
  `{schema, release_run, reported_conclusion, quality_run, verification_run, candidate, disposition,
  prepublication_denial, published, tag, manifest_verified, attestation_verified, published_bytes_verified,
  repository_signatures_verified, incident, evaluator, actors, environment_protection,
  publish_gate_variable}`. `publish_gate_variable` is always a nonempty JSON string (for example
  `"true"` or `"false"`) or JSON `null` when unset — never a JSON boolean. Run projections are
  `{repository, workflow_path, run_id, run_attempt, conclusion}` with positive integer coordinates;
  `conclusion` is one of `{success, failure, cancelled, action_required, neutral, skipped, stale,
  startup_failure, timed_out}`, and an unavailable or future value fails closed; booleans are JSON
  booleans; unavailable strings/objects are JSON `null`; `prepublication_denial` is copied byte-exact
  from the handoff for `rejected-before-publication` and is null for every other disposition;
  `reported_conclusion` is the handoff
  three-state projection; `evaluator` is the matched `post_release` shape; and the actor/environment
  objects are closed by AD-18. The closed `disposition` vocabulary and total mapping are:

  | Disposition | Required condition |
  | --- | --- |
  | `partial-publish-incident` | Any of the closed Priority 1 triggers holds — (a) `publication_started=true` (even with zero external bytes and/or a concurrent missing required artifact), (b) any external GitHub Release/draft/tag/asset or NuGet publication evidence exists, (c) external GitHub/NuGet inspection is inconclusive after `publication_started=true` OR after any non-`skipped` publisher job, (d) `published=true` while `publication_started=false` or while the publisher did not conclude `success`, or (e) publisher concluded `success` with non-null `release_plan` and `publish_gate_variable == "true"` while `publication_started=false` or `published=false` — AND full `compliant-candidate` verification does not succeed. |
  | `deferred-no-ci-handoff` | Priority 1 does not match; the sole normative member is a valid `hexalith.release-verification-handoff-deferred.v1` sentinel matching authenticated run coordinates (`candidate` matching valid 40-hex API `head_sha`), confirming no CI handoff was authenticated, the publisher never entered `production`, and no unexpected `production` approval was observed; terminal incident state per FC-DEP-1. |
  | `missing-artifact` | Priorities 1–2 do not match; a phase-required artifact, normative archive member (including a malformed or coordinate-mismatched deferred sentinel, but excluding a structurally valid coordinate-matched deferred sentinel disqualified solely by `review_state: "unexpected-approval"`), or required job topology (outside the three verified caller-skip shapes) is absent, duplicate, malformed, or unauthenticated. |
  | `rejected-before-publication` | Priorities 1–3 do not match; `release_run.run_attempt == 1`; `publish_gate_variable == "true"`; `publication_started=false`; `published=false`; no external bytes exist; all reached-phase contract, authorization, and AD-18 actor/environment checks pass (`review_state:"not-requested"` if publisher skipped, or `review_state:"approved"` plus compliant `environment_protection` if publisher entered `production`); and the authenticated handoff has one valid closed `prepublication_denial`. |
  | `non-compliant` | Priorities 1–4 do not match; any other authenticated contract, policy, evaluator, authorization, verification, `run_attempt > 1`, builder failure under non-`"true"` gate, non-`skipped` publisher under non-`"true"` gate or null `release_plan` with verified zero external bytes, or AD-18 actor/environment check fails, or zero/multiple Priority 6 states match. |
  | `gate-frozen` | Priorities 1–5 do not match; `release_run.run_attempt == 1`; `publish_gate_variable` is not literal `"true"`; builder concluded `success` or `skipped`; publisher verified `skipped`; `publication_started=false`; `published=false`; `prepublication_denial=null`; no external bytes exist; `environment_protection` is non-null; and AD-18 confirms `review_state:"not-requested"` with `approvers:[]`. |
  | `no-releasable-commits` | Priorities 1–5 do not match; `release_run.run_attempt == 1`; `publish_gate_variable == "true"`; builder succeeded with authenticated descriptor `release_plan:null`; publisher verified `skipped`; `publication_started=false`; `published=false`; `prepublication_denial=null`; no external bytes exist; `environment_protection` is non-null; and AD-18 confirms `review_state:"not-requested"` with `approvers:[]`. |
  | `compliant-candidate` | `release_run.run_attempt == 1`; `publish_gate_variable == "true"`; descriptor has a non-null `release_plan`; publisher concluded `success`; `publication_started=true`; `published=true`; `prepublication_denial=null`; AD-18 confirms `review_state:"approved"` with at least one authorized Release Owner and compliant `environment_protection`; and final manifest v4, mandatory attestation/fallback, immutable non-draft GitHub Release assets, NuGet packages, and repository signatures all verify. |

  Required artifacts are phase-dependent: the Release handoff is always required; the publication
  candidate is required after builder success; and a final manifest plus attestation projection are
  required after the protected authorization step succeeds and before publication starts. **Total
  ordered disposition precedence (evaluated strictly in order 1 → 6; applies identically to the
  classifier, ledger, and incident-recovery trigger):**
  1. **`partial-publish-incident` (closed predicate):** if **any** of the following holds:
     (a) authenticated `publication_started == true`,
     (b) any external GitHub Release/draft/tag/asset or NuGet publication evidence exists,
     (c) external GitHub/NuGet inspection is inconclusive after `publication_started == true` OR after
     any non-`skipped` publisher job,
     (d) `published == true` while `publication_started == false` or while the publisher did not
     conclude `success`, or
     (e) the protected publisher concluded `success` with a non-null `release_plan` and
     `publish_gate_variable == "true"` while `publication_started == false` or `published == false`
     — evaluate whether **every** `compliant-candidate` requirement succeeds; if all succeed, classify
     `compliant-candidate`, otherwise classify **`partial-publish-incident`** unconditionally. In
     particular, `publication_started == true` with zero external bytes (for example, the first
     draft-creation request failed before creating any external object) AND/OR a concurrent missing,
     expired, or unauthenticated required artifact ALWAYS resolves to `partial-publish-incident`, never
     `missing-artifact` or `non-compliant`.
  2. **`deferred-no-ci-handoff`:** otherwise, if `release-verification-handoff.deferred.json` is the
     sole normative member and satisfies every schema, literal, coordinate, no-unexpected-approval, and
     authenticated skipped-publisher/no-CI-handoff check above (transient `environments/production` or
     approvals API unavailability does not preempt Priority 2).
  3. **`missing-artifact`:** otherwise, if any phase-required artifact, normative archive member
     (including a malformed or coordinate-mismatched deferred sentinel, but excluding a structurally
     valid coordinate-matched deferred sentinel disqualified solely by `review_state:
     "unexpected-approval"`, which routes to Priority 5), or required job topology (outside the three
     verified caller-skip shapes) is absent, duplicate, malformed, or unauthenticated (transient
     actor/environment API unavailability does not preempt Priority 3).
  4. **`rejected-before-publication`:** otherwise, if `release_run.run_attempt == 1`,
     `publish_gate_variable == "true"`, `publication_started == false`, `published == false`, all
     reached-phase contract, authorization, and AD-18 actor/environment checks pass, and the handoff
     carries one valid closed `prepublication_denial`.
  5. **`non-compliant`:** otherwise, if any contract, policy, evaluator, authorization, verification,
     `run_attempt > 1`, builder failure/cancellation under non-`"true"` gate, non-`skipped` publisher
     under non-`"true"` gate or null `release_plan` with verified zero external bytes, or AD-18
     actor/environment check fails.
  6. **Disjoint non-incident states (`gate-frozen` / `no-releasable-commits`):** otherwise, match
     `gate-frozen` or `no-releasable-commits` (disjoint by `publish_gate_variable`, builder result,
     and `release_plan`, both requiring `release_run.run_attempt == 1`, non-null
     `environment_protection`, and AD-18 `review_state:"not-requested"` with `approvers:[]`).
     Zero or multiple matches fall back to `non-compliant`.

  A shared regression fixture across classifier, ledger, and recovery pins the exact
  `publication_started=true`, zero-external-bytes, missing-required-archive case to
  `partial-publish-incident` with mandatory `incident_recovery` preservation.

  `ledger.tag` equals `handoff.release.tag` (`descriptor.release_plan.tag` whenever non-null, else
  `null`). Under `publish_gate_variable == "true"`, a `build-publication-candidate` job that concludes
  `cancelled` (rather than `failure`) records `prepublication_denial: null` and classifies Priority 5
  `non-compliant` (`phase: "builder"`). `incident` is JSON `null` only for `no-releasable-commits`,
  `gate-frozen`, `rejected-before-publication`, and `compliant-candidate`; it is exactly `{kind, phase}`
  for `deferred-no-ci-handoff`, `missing-artifact`, `partial-publish-incident`, and `non-compliant`,
  with `kind == disposition` and `phase` in the total tie-break order `{ci-authentication,
  quality-authentication, builder, publisher, handoff, github-release, nuget, post-release, ledger}`
  (earliest enum entry wins when multiple phases fail within the same disposition):
  - `deferred-no-ci-handoff` → `ci-authentication`.
  - `missing-artifact`: missing/malformed CI handoff artifact → `ci-authentication`; missing/malformed
    `publication-candidate-*` → `builder`; missing/malformed `release-publisher-evidence-*` or
    post-authorization manifest/attestation → `publisher`; missing/malformed
    `release-verification-handoff-*`, malformed deferred sentinel, or missing/duplicate job topology →
    `handoff`.
  - `partial-publish-incident`: `publication_started == true` with zero external bytes, inconclusive
    inspection, or marker/publisher-conclusion contradiction → `publisher`; GitHub
    Release/tag/draft/asset mismatch or incomplete GitHub mutation → `github-release`; NuGet
    version/bytes/repository-signature mismatch (with GitHub intact) → `nuget`.
  - `non-compliant`: CI handoff/policy mismatch → `ci-authentication`; quality run mismatch →
    `quality-authentication`; builder failure under non-`"true"` gate or builder cancellation under
    `"true"` gate → `builder`; publisher violation, `verify-release-policy` rejection, human
    `production` rejection/cancellation, `run_attempt > 1`, or observed non-compliant AD-18
    actor/environment values → `publisher`; unavailable GitHub API responses (`actors: null`,
    `actors.environment: null`, `environment_protection: null`) or verifier closure failure →
    `post-release`; duplicate-key/append-only ledger violation → `ledger`. A machine observation is
  keyed by immutable Release-attempt `(release_run.repository, workflow_path, run_id, run_attempt)` and
  verification-run coordinates; a duplicate observation key must be byte-identical. The durable
  repository-tracked REL-AI-1 ledger is append-only: any incident observation permanently makes that
  Release attempt incident-bearing, and no later green observation can replace, weaken, or hide it.
  Release Owner sign-off never mutates that machine observation. It is a separate append-only
  `frontcomposer.release-ledger-signoff.v1` record exactly
  `{schema, observation_key, ledger_record_sha256, decision, signer, authority, approving_review}`:
  `observation_key` is
  `{release:{repository,workflow_path,run_id,run_attempt},
  verification:{repository,workflow_path,run_id,run_attempt}}`; `ledger_record_sha256` is the SHA-256
  of the machine record's AD-5 canonical bytes; `decision` is literal `confirmed`; and `signer` is the
  nonempty GitHub login of an authorized Release Owner. `authority` is
  `{policy_commit, policy_sha256}` and binds the machine observation's active policy, whose closed
  `release_owner_logins` array contains `signer`. `approving_review` is
  `{repository, pull_number, head_sha, review_id, state, submitted_at}` with safe-integer IDs, literal
  `APPROVED`, and canonical GitHub server time. The review body is exactly the AD-5 canonical JSON of
  `{schema:"frontcomposer.release-ledger-approval.v1", observation_key, ledger_record_sha256,
  decision:"confirmed", signer, authority}` with no surrounding text; its API user equals `signer`,
  it covers `head_sha`, and that unchanged head is merged to protected `main`.

  Sign-off follows `len(release_owner_logins)` in `authority` (mirroring AD-18's single- vs.
  multi-owner threshold):
  - **Multi-owner (`len(release_owner_logins) >= 2`):** Sign-off uses two non-squashed, append-only
    pull requests after the machine observation is durable. The approval PR adds exactly one approval
    payload at
    `governance/release-ledger/approvals/<release_run.run_id>-<release_run.run_attempt>-<verification_run.run_id>-<verification_run.run_attempt>-<signer>.json`;
    its Release Owner review body is the byte-identical approval JSON above. After that head merges,
    pinned ledger tooling authenticates the server review and opens a distinct projection PR that
    adds the resulting `frontcomposer.release-ledger-signoff.v1` record at
    `governance/release-ledger/signoffs/<release_run.run_id>-<release_run.run_attempt>-<verification_run.run_id>-<verification_run.run_attempt>-<signer>-<review_id>.json`
    without changing the observation or approval payload. The projection PR must itself merge
    unchanged through protected `main` with an authorized Release Owner approval; verification
    discovers the unique associated merged PR for the commit that first added the signoff,
    authenticates its head and approval through the API, and rejects squash/rebase, replacement, or a
    direct push. The signoff projection must byte-match the first PR's authenticated API response and
    is valid only after the projection PR merges.
  - **Single-owner (`len(release_owner_logins) == 1`):** Because GitHub rejects pull-request
    self-approval (HTTP 422) from a sole contributor, sign-off uses **one** non-squashed, append-only
    PR merged unchanged through the no-bypass `main` ruleset (PR required, required live checks,
    GitHub Rulesets rule `{"type": "required_signatures"}`, merge-commits-only
    `allowed_merge_methods: ["merge"]`, no direct push or squash/rebase) adding exactly one
    `frontcomposer.release-ledger-solo-signoff.v1` file at
    `governance/release-ledger/signoffs/<release_run.run_id>-<release_run.run_attempt>-<verification_run.run_id>-<verification_run.run_attempt>-<signer>.json`
    with exact closed members `{schema:"frontcomposer.release-ledger-solo-signoff.v1",
    observation_key, ledger_record_sha256, decision:"confirmed", signer, authority}` (no
    self-referential commit or PR fields inside the file) without modifying the machine observation.
    This schema is valid **strictly** when `len(release_owner_logins) == 1` in `authority` and fails
    closed whenever `len(release_owner_logins) >= 2`. Verification identifies the unique non-squashed
    2-parent merge commit `M` on `main`'s first-parent history that introduced that file via
    `GET /repos/<owner>/<repo>/commits/<M>/pulls`, confirms `M^2 == pr.head.sha` and
    `M.verification.verified == true` (accepting `M.committer.login == "web-flow"` or `signer` on the
    GitHub merge commit `M`), authenticates through GitHub's Commits API that **every commit in the PR
    (`M^1..M^2`, including `pr.head.sha`)** carries `verification.verified == true`,
    `verification.reason == "valid"`, and `author.login.lower() == committer.login.lower() ==
    signer.lower()` (explicitly rejecting `web-flow` auto-signing on PR commits), confirms the required
    live check passed on that unchanged head, and rejects direct push, squash/rebase, unsigned/unverified
    commits, or replacement.

  A normalized GitHub login matches
  `[A-Za-z0-9](?:[A-Za-z0-9-]{0,37}[A-Za-z0-9])?`; its original API spelling appears in the body while
  its ASCII-lowercase spelling appears in the path. Exactly one signoff (and, in multi-owner mode, one
  approval payload) per `(observation_key, lowercase signer)` is valid; duplicate or replacement paths
  fail closed. Sign-off is valid only for a `compliant-candidate` observation. Zero valid sign-offs
  leaves the publication visibly pending; later distinct-owner sign-offs sort by lowercase signer and
  may append but cannot alter the observation or make an incident green. This mechanism is
  implementation-ineligible until the no-bypass ruleset in Deferred exists.

  Immutable GitHub Release assets are durable evidence; run artifacts are short-retention replay
  material. For every `partial-publish-incident` classified under Priority 1 above (including an
  incomplete or absent product Release after `publication_started=true` with zero external bytes
  and/or a missing required artifact, or any external bytes observed with `publication_started=false`),
  the candidate-free `.github/workflows/release-incident-preservation.yml` workflow runs as the AD-12
  `incident_recovery` stage under the protected `production` environment. It is triggered strictly by
  Release Owner `workflow_dispatch` on `refs/heads/main` with live-`main` parity (`github.sha == live
  main` before resolving `head_sha^1`), pre-write AD-18 `production` environment/approvals verification
  and workflow-path authentication, and closed positive-integer inputs `{release_run_id,
  release_run_attempt, verification_run_id, verification_run_attempt}` (`verification_*` optional when
  preserving directly after a Release crash). It authenticates the target Release and verification runs
  via Actions APIs and resolves `candidate` deterministically: from authenticated `ci_handoff.candidate`
  / `release_handoff.candidate` / `publication-started.json` when present, falling back strictly to the
  authenticated Release API `head_sha` when handoff artifacts are absent or quarantined. Each recovery run creates a
  separate immutable prerelease whose tag and name are exactly
  `release-evidence/incident/<release_run.run_id>-<release_run.run_attempt>/<recovery_run.run_id>-<recovery_run.run_attempt>`,
  pointing to the authenticated candidate. The entire `release-evidence/incident/` namespace is
  reserved and excluded from version discovery and product-release selection.

  Its mandatory `incident-evidence.json` is closed schema
  `frontcomposer.release-incident-evidence.v1`, exactly
  `{schema, release_run, recovery_run, candidate, disposition, observed_at, slots}`. `release_run` and
  `recovery_run` use `{repository, workflow_path, run_id, run_attempt}`; `slots` has exactly
  `{publication_candidate, descriptor, ci_handoff, release_handoff, publication_started,
  publisher_evidence, manifest, authorization,
  ledger_observation, github_inventory, nuget_inventory, prior_recovery_inventory}` (where
  `publication_candidate`, `release_handoff`, `publication_started`, and `publisher_evidence` bind the
  raw downloaded `.zip` archive bytes, while `descriptor`, `ci_handoff`, `manifest`, `authorization`,
  `ledger_observation`, and the three inventory slots bind their exact extracted/recorded JSON bytes). Each slot is
  exactly `{status, name, sha256, size, reason}`. `status` is `present`, `quarantined`, or `absent`:
  present has a unique asset name, strict digest, non-negative safe-integer size, and null reason;
  quarantined has the same byte identity plus reason `authentication-failed`; absent has null
  name/digest/size and reason in `{not-produced, not-recorded, expired, api-unavailable}`. Every fetched
  byte is present or quarantined; absence/error claims are backed by the captured authenticated API
  response or transport-error record in the corresponding inventory asset. Asset names are ASCII
  case-insensitively unique, and every non-absent slot's bytes must match its asset. Missing slots,
  invalid combinations, digest drift, or a mutable/draft evidence Release fails preservation.

  A recovery crash never adopts, replaces, or deletes its partial tag, draft, or assets. A later run
  uses its own run-bound namespace and records all earlier recovery states in
  `prior_recovery_inventory`; product retry remains forbidden until one evidence Release is verified
  non-draft and immutable and accounts for every prior recovery attempt. If GitHub Releases cannot
  accept this evidence, retry remains forbidden until the service is available and the evidence
  Release is verified immutable. The read-only verifier never receives write scope; only this
  separately approved, exact `incident_recovery` closure may create evidence in the reserved namespace.

  Before any retry or later dispatch after an incident, the Release Owner follows
  `docs/release-incident-response.md`: acknowledge and record containment, set the publish gate false,
  preserve and verify that immutable evidence Release, disable/revoke the NuGet.org Trusted Publishing
  policy binding `Hexalith/Hexalith.FrontComposer` + `release-publish.yml` + `production` (confirming
  expiry/revocation of any minted 1-hour ephemeral key and rotating any legacy secret if exposure is
  possible), inventory every external side effect,
  unlist rather than replace affected packages, and issue any correction under a new version. The gate
  may be re-enabled only after cause/remediation are documented, independent verification is complete,
  and the Release Owner approves. Race, pre-manifest failure, split-topology, duplicate-name,
  state-mapping, attestation/fallback, and incident-monotonicity fixtures pin this contract.

### AD-16 — `[ADOPTED]` Hexalith.Builds workflow revision is an owner-accepted external input

- **Binds:** primary CI, the FrontComposer Release closure, GOV-1 completion and governed releases.
- **Prevents:** FrontComposer editing shared Builds source, silently weakening provenance, or claiming completion against a mutable reference.
- **Rule:** CI and release each pin one immutable 40-hex Builds execution commit; both must lie in the
  accepted lineage. `builds_execution_sha` identifies the Release actions. Mechanical admission
  requires **three conditions** (PR-gate policy addition of a new `builds_execution_sha` enforces
  Conditions 2 + 3 plus human owner review, and enters Condition 1 once merged and activated as a prior
  base; runtime Release, post-release verification, and conformance enforce all three conditions):
  1. **FrontComposer first-parent active-base policy history (runtime/conformance):** under
     merge-commits-only (`allowed_merge_methods: ["merge"]`) `main`, the commit must appear in a policy
     revision that became the active base of a later `main` commit along the first-parent chain back to
     the owner-accepted BUILD-REL-1 anchor `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a` (Builds issue 17,
     2026-08-08).
  2. **`Hexalith.Builds` Git commit ancestry:** the pinned commit must be equal to or a Git descendant
     (`git merge-base --is-ancestor`) of `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a` inside
     `github.com/hexalith/hexalith.builds`.
  3. **Closed qualifying action-path predicate:** Builds-hosted CI workflow pins retain their
     `domain-ci.yml` reusable-commit predicate. For FrontComposer Release, the active policy's closed
     `release_implementation_action_paths` set is the **sole authoritative allowlist** of qualifying
     Builds implementation action paths (seeded initially with `{Github/publish-domain-release/action.yml,
     Github/verify-publication-candidate/action.yml, Github/emit-release-handoff/action.yml}`, and
     replaceable via policy update without retaining retired paths): `evaluator.actions` must contain
     every path in `policy.release_implementation_action_paths`, and every such Builds action pin must
     equal `builds_execution_sha`; a catalog gitlink, historical publisher pin, or unrelated Builds
     helper action (`Github/initialize-build/action.yml`, `Github/dapr-init/action.yml`, etc.) cannot
     admit `builds_execution_sha`.
  The lineage admits; only rows present in the active policy authorize, so retiring a pin is a policy
  change that removes its rows under AD-12 delayed activation, after which a workflow revert to that
  pin fails closed. Each pinned commit and its exact workflow/action blob closure live in the
  active policy before integration. No reusable-workflow integration, GOV-1 completion claim, or
  release eligibility exists against a commit outside the lineage. The Builds catalog gitlink (AD-8
  graph identity) and the execution commits are independent identities. Builds owns the reusable
  contract's shared workflow/action code, inputs and minimum permissions. FrontComposer owns its two workflow blobs, publication-candidate/manifest/evidence schemas, exact output bytes, classification and publication/verification. The Release Owner owns production approval, credentials, exceptions and incident containment. FrontComposer may select only a lineage
  commit. A FrontComposer-owned contingency outside the lineage requires a dated Release Owner +
  Architect decision with scope, expiry, migration trigger, and equivalent proofs.

### AD-17 — `[ADOPTED]` manifest v4 binds selected runs, attestation, and workflow provenance

- **Binds:** manifest producer, offline/live verifiers, fallback digest, Governance pins, and fixtures.
- **Prevents:** two producers projecting CI/Release provenance into different member sets or digest material.
- **Rule:** the split publisher uses `hexalith.release-evidence.v4`. After cutover v3 remains byte-preserved
  audit evidence and is never eligible for new publication. `hexalith.release-evidence.v4` is strictly
  closed, duplicate-rejecting, and has **exact top-level members** `{manifest_schema, commit_sha, tag,
  run_id, workflow_ref, sbom_hash, benchmark_summary_hash, packages, release_definition_fingerprints,
  package_set_fingerprint, helper_version, dependency_graph, dependency_policy, quality_run,
  attestation, workflow_provenance, seal}` (replacing optional v3 `attestation_bundle` with required
  closed `attestation` and adding `quality_run`; `seal` is absent only in the transient pre-seal
  output before `seal-manifest` and mandatory everywhere else):
  - `manifest_schema`: literal `"hexalith.release-evidence.v4"`.
  - `commit_sha`: lowercase 40-hex candidate commit (matching `dependency_graph.root.commit`); `tag`:
    `"v" + release_plan.version`; `run_id`: positive safe integer Release run ID; `workflow_ref`: exact
    literal `"Hexalith/Hexalith.FrontComposer/.github/workflows/release.yml@refs/heads/main"`;
    `sbom_hash` and `benchmark_summary_hash`: lowercase 64-hex SHA-256 of the authenticated SBOM and
    benchmark summary files named by `publication-candidate.v1`'s `evidence_files.{sbom,
    benchmark_summary}` entries.
  - `packages`: array sorted ordinally by `package_id` of closed objects `{package_id, version,
    commit_sha, artifact_path, checksum, symbol_artifact, symbol_checksum, sbom_component,
    attestation_status, publish_status}` matching the prior-base policy `release_package_ids` inventory
    and authenticated descriptor digests, where `artifact_path` is the descriptor `path`,
    `symbol_artifact` is the descriptor symbol `path` or JSON `null` when symbols are not required,
    `symbol_checksum` is lowercase 64-hex SHA-256 or JSON `null` when `symbol_artifact` is `null`
    (retiring v3's `"not-required"` sentinel in v4), `sbom_component` equals `package_id`,
    `attestation_status` equals `attestation.status`, and `publish_status` is literal `"pending"` in
    the pre-seal manifest.
  - `release_definition_fingerprints`: closed `{relative_path: 64-hex sha256}` map covering exactly
    the closed AD-12 `RELEASE_DEFINITION_FILES` set (committed Git blobs at `candidate`, or for a path
    under a gitlink such as `references/Hexalith.Builds/Props/Directory.Packages.props`, at the
    selected gitlink commit per AD-9; never working-tree reads or `"missing"` sentinels);
    `package_set_fingerprint`: raw committed blob SHA-256 of `candidate:eng/release-package-inventory.json`.
  - `helper_version`: closed `{version, content_sha256}` identifying the pinned `Hexalith.Builds`
    publisher helper semantic version (strict AD-19 SemVer grammar) and AD-5 canonical SHA-256 over the
    closed `{repo_relative_path: raw_blob_sha256}` map of every regular file (`100644`) under
    `Github/publish-domain-release/` (paths relative to the `Hexalith.Builds` repository root, e.g.,
    `Github/publish-domain-release/action.yml`) at `builds_execution_sha` (verified against
    `builds_execution_sha`, never against local `eng/release_evidence.py` bytes).
  - `dependency_graph` (complete AD-5 envelope), `dependency_policy` (AD-14 projection), `quality_run`
    (the exact AD-13 selected projection), `attestation` (the exact AD-15 `{status, bundle, fallback}`
    projection), `workflow_provenance` (exact `{ci, release, definition_digest}` below), and `seal`
    (AD-14 `{algorithm, hash, sealed_at}` hashing all 16 other top-level members).
  A mandatory shared golden `hexalith.release-evidence.v4` + `seal.hash` fixture binds the `Hexalith.Builds`
  publisher action and FrontComposer `eng/release_evidence.py` verifier. `quality_run` is sealed denial evidence but is not an evaluator
  trust source and does not enter `definition_digest`. The manifest and Release handoff attestation
  projections must be byte-identical; AD-14 seals it, and producer, verifier, fixtures, and fallback
  digest material migrate atomically. `ci` is exactly
  `{run, evidence_sha256}` where `run` is
  `{repository, workflow_path, run_id, run_attempt, event, branch, head_sha}` projected from the
  authenticated CI handoff (`head_sha` = handoff `run.candidate`, event `push`, branch `main`) and
  `evidence_sha256` is the raw CI handoff JSON SHA-256, which transitively binds the CI evaluator
  closure. `release` is exactly `{caller, reusable, builds_execution_sha}`. Each workflow coordinate is `{repository, workflow_path, commit, blob_sha256}`. For FrontComposer, the caller and reusable are respectively `.github/workflows/release.yml` and `.github/workflows/release-publish.yml` in `github.com/hexalith/hexalith.frontcomposer`, both at the candidate. The signer's digest is the called workflow commit. `builds_execution_sha` binds the separately accepted Builds actions. Historical Builds-hosted records use the original Builds workflow coordinate and equality with its execution SHA. `definition_digest` is SHA-256 over the AD-5 canonical
  bytes of `{ci, release}` and is the `workflow_definition` input of AD-9. Offline verification
  recomputes the digest and rejects any unequal projection. Run coordinates are JSON integers >= 1;
  identities, paths, commits, and hashes follow the Consistency Conventions. Actors and approvals never
  enter the sealed manifest; their home is the AD-15 ledger record. The manifest cannot contain the
  digest of the archive that contains it; AD-19 binds its internal files and AD-15 independently binds
  the uploaded archive coordinate/digest, avoiding self-reference and a manifest-schema bump.

### AD-18 — `[ADOPTED]` publication actor and least-privilege stage tokens

- **Binds:** `ci.yml`, `release.yml`, `release-publish.yml`, `release-evidence.yml`, `release-incident-preservation.yml`, `gov1-conformance.yml`, and Governance static assertions.
- **Prevents:** any write collaborator publishing, a job with write scope consuming candidate code, or artifact deletion breaking handoff immutability.
- **Rule:** workflow-level permissions are `contents: read` plus `actions: read` only where an Actions
  API consumer needs it; unspecified permissions are `none`. CI, graph/semantic gates, affected builds,
  `gov1-conformance.yml` (running on GitHub-hosted `ubuntu-24.04` with read-only `contents: read` and
  `actions: read`), and the AD-19 builder have no environment, no secret, no OIDC/attestation
  permission, and no write scope. Their candidate checkout and all candidate-controlled restore/build/pack/release-planning code
  therefore execute only with a read-only token. `pull_request_target`, `actions: write`, and any job
  that combines candidate code with a secret or write scope are forbidden.

  Only the AD-19 candidate-free publisher/attester may hold product publication authority. It runs under the
  `production` environment, whose protection requires Release Owner review, allows deployments from
  `main` only, and grants no admin bypass. The protected job in FrontComposer’s `release-publish.yml` binds `production`. The caller may
  delegate only `{contents, id-token, attestations}` write scopes plus `actions: read` (legacy
  `issues: write` and `pull-requests: write` are forbidden), and each
  protected job receives only its required subset. `artifact-metadata: write` is forbidden because
  AD-19 disables registry push and storage-record creation. Before minting attestations or calling
  `NuGet/login`, pinned publisher code MUST verify: (a) `github.run_attempt == 1`; (b) live
  `GET /repos/<owner>/<repo>/environments/production` + `deployment-branch-policies` satisfies the
  compliance predicate below (`can_admins_bypass == false`, nonempty `required_reviewers`,
  `prevent_self_review == true` when `len(release_owner_logins) >= 2`, and `custom_branch_policies ==
  true` with exact single `{name: "main", type: "branch"}` policy); (c) live
  `GET /repos/<owner>/<repo>/actions/runs/<run_id>/approvals` contains at least one `approved`
  `production` review from `release_owner_logins` (matched via `login.lower()`); and (d) when
  `len(release_owner_logins) >= 2`, at least one authorized approver is distinct (case-insensitively)
  from `dispatching_actor` and `triggering_actor`. Only after those checks, artifact authentication,
  attestation/fallback verification, and `publish_authorized=true` succeed may the pinned `NuGet/login`
  step exchange GitHub OIDC for a one-hour NuGet credential. `nuget_user` is required unconditionally
  in prior-base `eng/dependency-graph-policy.json` AND must equal the literal `NuGet/login` `with.user`
  in the pre-authorized `release-publish.yml` blob (asserted equal before login; never read from a
  mutable repository variable). The identity binds FrontComposer, `release-publish.yml`
  and `production`. Only the pinned publication action receives the key. Forbid `secrets: inherit` and
  forwarding a publishing secret. GitHub grants job permissions at job scope. Only pre-authorized owner
  code executes there. Archive and digest authentication precede any OIDC request or write. Candidate
  bytes are always data. Reusable-workflow permissions may
  be maintained or reduced, never elevated, so the exact caller and reusable blobs are both part of
  the static assertion surface. Governance fails if either phase violates these rules.

  The only other Release-writing actor is AD-12 stage `incident_recovery`: the candidate-free
  `.github/workflows/release-incident-preservation.yml` job runs on GitHub-hosted `ubuntu-24.04` under
  the same protected `production` environment with only `contents: write` plus the read permissions
  needed to fetch authenticated evidence. It has no NuGet or other secret, OIDC, `attestations: write`,
  package permission, arbitrary tag input, or product-Release authority. Literal owner code constructs
  the AD-15 reserved tag from authenticated run integers and may create assets only below
  `release-evidence/incident/`; static hostile-namespace, product-tag, NuGet-endpoint, candidate-code,
  and permission-escalation fixtures reject any broader behavior. The AD-19 builder, publisher,
  `post_release` verifier, and incident recovery jobs all run on GitHub-hosted `ubuntu-24.04`; the
  runner label and literal workflow/action closures are Governance assertions, and self-hosted or
  Windows/macOS variants are ineligible.

  Environment protection is platform state sampled pre-publication by `release-publish.yml` and
  post-release by `release-evidence.yml`. The ledger
  `environment_protection` value is JSON `null` **strictly** when the GitHub `environments/production`
  API (or, when `custom_branch_policies` is true, its `deployment-branch-policies` sub-endpoint) is
  unavailable or malformed; otherwise it is the closed object `{name, observed_at, required_reviewers,
  prevent_self_review, can_admins_bypass, deployment_branch_policy}`: `name` is `production`,
  `observed_at` obeys the Consistency Conventions, and `required_reviewers` is an array of `{type, id,
  login, slug}` sorted ordinally by `(type, id)` (with `id` numeric ascending) where `type` is `User`
  or `Team`, `id` is a positive safe integer, and exactly one of `login`/`slug` is a nonempty string
  matching the type while the other is null. The next two members are booleans.
  `deployment_branch_policy` is JSON `null` when GitHub returns `null` on a valid 200 OK response (no
  branch restriction configured — valid sampled evidence that fails the `main`-only compliance check
  below), or `{protected_branches, custom_branch_policies, policies}` with booleans and an array of
  closed `{name, type}` entries (`type` in `{"branch", "tag"}`) sorted ordinally by `(type, name)`
  fetched from `GET /environments/production/deployment-branch-policies` (`[]` when
  `custom_branch_policies == false`).

  Because GitHub's `GET /actions/runs/<run_id>/approvals` endpoint is `run_id`-scoped (not
  `run_attempt`-scoped and exposes no approval timestamp), **governed Release attempts require
  `release_run.run_attempt == 1` (fresh `workflow_dispatch`)** so deployment review history is 1:1 with
  the attempt; any `run_attempt > 1` re-run is rejected pre-publication by `release-publish.yml` and
  fails closed at AD-15 Priority 5 (`non-compliant`, or Priority 1 `partial-publish-incident` if
  Priority 1 applies). `actors` is JSON `null` strictly when run-level actor metadata cannot be authenticated;
  otherwise it is `{dispatching_actor, triggering_actor, environment}` with nonempty actor login
  strings. `actors.environment` is JSON `null` **strictly** when the GitHub run approvals API
  (`GET /actions/runs/<run_id>/approvals`) or `environments/production` API is unavailable or
  malformed (distinguishing unavailable API data from observed zero approvals). When both APIs succeed,
  `actors.environment` is the closed 4-member object
  `{name, review_state, approvers, approval_observed_at}`:
  - `name` is literal `"production"`.
  - `approval_observed_at` equals `environment_protection.observed_at`, the verifier's sampling
    time—not an approval-event timestamp GitHub does not expose.
  - `approvers` is the unique array of GitHub login strings (preserving original API spelling, sorted
    by `(login.lower(), login)`) from all GitHub review-history `approved` records naming `production`
    (`[]` when zero such records exist).
  - `review_state` is closed to `{"not-requested", "approved", "missing-approval",
    "unexpected-approval"}`, determined deterministically from the authenticated publisher job state
    (recognizing all three AD-15 verified caller-skip shapes from
    `GET /actions/runs/<run_id>/attempts/<run_attempt>/jobs` — `release / publish-publication-candidate`
    `skipped`, caller-level `release` `skipped`, or both omitted while
    `release_run.job_results["release"]` records `"skipped"` and no other publication-capable job ran —
    as a verified skipped publisher) and `approvers`:
    - `"not-requested"`: the authenticated Jobs API proves the protected publisher was verified
      `skipped` (never entered `production`) AND `approvers` is `[]`. This is the sole valid
      `actors.environment` representation for verified skipped-publisher non-incident attempts
      (`gate-frozen`, `no-releasable-commits`, and pre-publisher `rejected-before-publication`, all
      with `incident: null`), and requires `environment_protection` to remain sampled and non-null.
    - `"approved"`: the protected publisher entered `production` (did not conclude `skipped`),
      `approvers` is **nonempty**, `approvers` contains at least one login matching (via
      `login.lower()`) the active policy's ASCII-lowercase `release_owner_logins`, AND whenever
      `len(release_owner_logins) >= 2`, at least one such authorized approver is distinct
      (case-insensitively) from `dispatching_actor` and `triggering_actor` (preventing transient
      `prevent_self_review` TOCTOU toggles from yielding `compliant-candidate`). Verified `"approved"`
      state is mandatory whenever the protected publisher runs (including `compliant-candidate` and any
      post-entry `rejected-before-publication`).
    - `"missing-approval"`: the protected publisher entered `production`, the approvals API succeeded,
      and the `"approved"` predicate above is not satisfied (zero approvals, no authorized owner login,
      or self-only approval when `len(release_owner_logins) >= 2`; any observed logins are retained
      sorted/unique in `approvers` as forensic evidence).
    - `"unexpected-approval"`: the protected publisher was verified `skipped` (never entered
      `production`), yet the approvals API returned a nonempty `approvers` set for `production`.

  **Environment-protection compliance predicate:** `environment_protection` is compliant iff it is
  non-null, `can_admins_bypass == false`, `required_reviewers` is nonempty, `prevent_self_review ==
  true` whenever `len(release_owner_logins) >= 2`, and `deployment_branch_policy` is non-null with
  `protected_branches == false`, `custom_branch_policies == true`, and `policies == [{"name": "main",
  "type": "branch"}]` (explicitly rejecting `protected_branches == true` and any `type == "tag"`
  policy). This compliance predicate is mandatory pre-publication and post-release whenever the
  protected publisher enters `production` (including `compliant-candidate` and post-entry
  `rejected-before-publication`); for verified skipped-publisher pre-publication attempts
  (`gate-frozen`, `no-releasable-commits`, pre-publisher `rejected-before-publication`),
  `environment_protection` must still be sampled and non-null and records the live protection state
  truthfully as evidence (while the GOV-1 conformance gate separately asserts compliant protection on
  its `gate_frozen_release` ledger).

  These records are evidence; platform enforcement is the trust gate. Under AD-15's total ordered
  precedence (1 → 6), any `actors: null`, `actors.environment: null`, `environment_protection: null`,
  `review_state: "missing-approval"`, `review_state: "unexpected-approval"`, `release_run.run_attempt
  > 1`, or non-compliant `environment_protection` when the protected publisher ran evaluates at
  **AD-15 Priority 5 (`non-compliant`)** — it never preempts higher-precedence AD-15 Priority 1
  (`partial-publish-incident`), Priority 2 (`deferred-no-ci-handoff`, except that an observed
  `review_state: "unexpected-approval"` disqualifies Priority 2 and routes a structurally valid
  deferred sentinel to Priority 5), or Priority 3 (`missing-artifact`), and it always disqualifies
  `compliant-candidate` (at Priority 1), Priority 4 (`rejected-before-publication`), and Priority 6
  (`gate-frozen`, `no-releasable-commits`). Mandatory ledger fixtures pin expected bytes for
  verified skipped publisher (`review_state: "not-requested"`, `approvers: []`, `incident: null`),
  approved publisher (`review_state: "approved"`), publisher running without authorized Release Owner
  approval (`review_state: "missing-approval"`), non-compliant `environment_protection` when the
  publisher ran, `run_attempt > 1` re-run rejection, and unavailable approvals/environment API
  (`actors.environment: null`). When a second Release Owner exists, `prevent_self_review` must be true.

  Every handoff/publication-candidate artifact name embeds run coordinates; one producing step uploads
  it once, upload/name conflict fails, and consumers treat zero or multiple matches as forgery. The
  pinned v4+ artifact action returns a SHA-256 digest, but consumers also authenticate the run/artifact
  API coordinate and recompute the downloaded archive hash; a warning-only digest mismatch is failure.
  Artifacts are short-retention transfer, never durable authorization, and expiry requires a new CI or
  Release run rather than reconstruction.

### AD-19 — `[ADOPTED]` build and publication are privilege-separated

- **Binds:** the FrontComposer Release caller, protected publisher, accepted Builds actions, publication-candidate artifact, attester and split-phase fixtures.
- **Prevents:** candidate-controlled MSBuild, package hooks, shell, release configuration, or plugins executing with GitHub/NuGet publication authority.
- **Rule:** FrontComposer `release.yml` authenticates the dispatch and runs exactly one read-only `build-publication-candidate` role. Its distinct same-repository `release-publish.yml` runs the protected `publish-publication-candidate` role under `production`. The called workflow owns the OIDC job identity. The publisher executes only the pre-authorized workflow and its pinned actions. The builder checks out only the exact AD-13 candidate with
  `submodules: false`, initializes only dependencies declared by FrontComposer's root `.gitmodules`,
  never performs recursive or nested-submodule initialization, and may execute its
  restore/build/pack/release-planning surface. It must run the package inventory, exact-package tests,
  package-consumer validation, checksums, SBOM generation, benchmark summary, and symbol evidence
  required by FR-24 against that one prepared set before uploading exactly one
  `publication-candidate-<run_id>-<run_attempt>` artifact. Every required evidence file appears in the
  descriptor inventory. Builder-side manifest/check/classification output is diagnostic early denial,
  never a seal or authorization consumed by publication. The builder obeys AD-18's
  secretless/read-only boundary and performs no external publication.

  The archive contains exactly one `publication-candidate.json` plus its declared files. The
  duplicate-member-free descriptor is `hexalith.publication-candidate.v1`, exactly
  `{schema, release_run, ci_run, quality_run, candidate, ci_handoff_sha256, dependency_policy,
  evaluator, release_plan, evidence_files, files}`:
  `release_run` is `{repository, workflow_path, run_id, run_attempt}` (`workflow_path:
  ".github/workflows/release.yml"`); `ci_run` is `{repository, workflow_path, run_id, run_attempt}`
  identifying the authenticated `ci.yml` push run so the publisher downloads and authenticates
  `dependency-release-handoff-<ci_run.run_id>-<ci_run.run_attempt>` directly without re-selecting CI;
  `quality_run` is the exact AD-13 selected projection copied from `verify-source` (re-authenticated
  by coordinate, never re-selected); `candidate` is the AD-13 commit;
  `ci_handoff_sha256` is the authenticated raw handoff hash; `dependency_policy` is the AD-14 projection;
  `evaluator` is the AD-13 Release evaluator; `release_plan` is JSON `null` for no releasable commit or
  exactly `{version, tag, release_name, release_notes_path}` with nonempty strings and a declared
  `release-metadata` path; `evidence_files` is JSON `null` when `release_plan` is `null` or exactly
  `{sbom, benchmark_summary, checksums, package_inventory, test_results, consumer_validation}` mapping
  each required FR-24 evidence role to a declared `role: "evidence"` member in `files[*].path`. `version` is a strict canonical NuGet/SemVer subset of at most 128 ASCII
  bytes: exactly three dot-separated decimal components in `0..2147483647`, with no leading zero
  except the single digit `0`, optionally followed by `-` and one or more dot-separated lowercase
  `[0-9a-z-]+` identifiers; a numeric prerelease identifier has no leading zero. Empty identifiers,
  uppercase, whitespace, a fourth numeric component, and `+` build metadata are rejected. For a
  release, NuGet's normalized package identity must byte-equal this `version`, every package version
  and the sealed manifest version equal it, `tag == "v" + version`, and release notes are valid UTF-8 of at most 1 MiB passed
  as an API body/file rather than shell text. `files` contains every other archive member exactly once as
  `{path, asset_name, sha256, size, role}`, unique and ordinally sorted by path, with `role` in
  `{package, symbol, evidence, release-metadata}`. Paths obey the Consistency Conventions, sizes are
  non-negative integers, package/symbol rows exactly match the sealed inventory, and undeclared
  members, links, special files, duplicates, or digest/size drift fail closed. `asset_name` is JSON
  `null` for release metadata consumed only as API input; otherwise it matches
  `[A-Za-z0-9](?:[A-Za-z0-9._-]{0,126}[A-Za-z0-9])?` (1–128 ASCII characters). Non-null names are
  ASCII case-insensitively unique across all rows, become the exact GitHub Release destination names,
  and are checked for collision before any publication side effect.

  `release-publish.yml` closes `workflow_call.inputs` strictly to the single optional input
  `attestation-fallback-request` (empty string when attested; **zero candidate-derived inputs** — no `version`, `tag`, or
  builder output input; `ci_run` and `quality_run` arrive inside the authenticated
  `publication-candidate.v1` descriptor and are independently authenticated via Actions API against
  `candidate` and `ci_handoff_sha256`). Expression interpolation (`${{ ... }}`)
  inside `run:` blocks is forbidden across all governed workflows (`env:` marshaling + strict validation
  only). The protected publisher executes in one unambiguous linear order:
  1. **AD-18 pre-publication checks & artifact anti-squatting:** verify `run_attempt == 1`, live
     `GET /environments/production`, live `/approvals` authorized Release Owner (and `approver != actor`
     when `len >= 2`), `nuget_user` policy-vs-workflow equality, and run-artifact list cleanliness per AD-15.
  2. **Archive & inner-package authentication:** download the raw `publication-candidate-*` ZIP through
     the authenticated Actions REST endpoint by Release run/attempt, name, ID, and digest and apply AD-7
     before extraction (forbidding `actions/download-artifact` before scan); validate the descriptor,
     `ci_run` (fetching and verifying `dependency-release-handoff-*` against `ci_handoff_sha256`),
     `quality_run`, policy/evaluator projections, file inventory, candidate, and release plan; run AD-7's
     streaming ZIP scanner using the **publication-candidate caps** (256 members, 128 MiB/member, 1 GiB
     total) over every inner `.nupkg` and `.snupkg` (rejecting duplicate entries, LFH-vs-CD mismatches,
     unsafe paths, and pre-existing `.signature.p7s`); require exactly one root `<id>.nuspec` per
     `.nupkg` and `.snupkg`, parse each `.nuspec` with XML DTD and entity expansion disabled to assert
     a strict 1:1 bijection with the prior-base policy's closed `release_package_ids` inventory and that
     every `<version>` byte-equals `descriptor.release_plan.version`; and treat every extracted byte as
     non-executable data.
  It never checks out FrontComposer, imports a module from the archive, runs restore/build/pack/install,
  executes a package lifecycle hook, or loads candidate `.releaserc`/Semantic Release configuration or
  plugins. Any release engine, configuration, plugin, action, signer, and publisher it executes is
  pinned owner-controlled code in the exact reusable closure. It publishes only descriptor/manifest-
  authorized bytes with literal argv/API fields; release notes and metadata remain bounded data.
  3. **Attestation or approved-unsupported fallback:** only after steps 1–2 succeed may it mint and
     verify GitHub provenance attestations over every verified package digest or validate the AD-9
     sealed `approved-unsupported` fallback. The attester specified here is
  `actions/attest@f7c74d28b9d84cb8768d0b8ca14a4bac6ef463e6` (v4.2.0; upstream v4.2.2 verified). Its
  exact bytes must be part of the authorized closure before use. Pinned publisher code creates a
  checksum file `<sha256>  <asset_name>` sorted ordinally by `asset_name` from the authenticated
  package pairs and passes only `subject-checksums`, with `push-to-registry: false`,
  `create-storage-record: false`, `show-summary: false`, and the current protected-job token.
  Verification executes a closure-listed literal-commit owner action whose bundled verifier and pinned
  Sigstore/GitHub TUF trusted root JSON are pinned with the action bytes (ambient `gh`, `cosign`, or a
  runtime-installed verifier is forbidden), and mandates Rekor transparency-log inclusion proof or
  RFC 3161 signed timestamp verification within the Fulcio leaf certificate's validity window. Its
  policy is the semantic equivalent of `gh attestation verify` with exact repository
  `Hexalith/Hexalith.FrontComposer`, signer workflow
  `Hexalith/Hexalith.FrontComposer/.github/workflows/release-publish.yml`, signer digest
  `reusable.commit` (`candidate`), source ref `refs/heads/main`, source digest equal to `candidate`,
  predicate type `https://slsa.dev/provenance/v1`, and self-hosted runners denied. After signature,
  timestamp/log, and certificate-chain verification succeeds, it MUST assert every Fulcio X.509
  extension explicitly (critical under same-repo OIDC where every FrontComposer workflow shares
  `build-signer-digest == candidate`): OIDC issuer `https://token.actions.githubusercontent.com`,
  `SAN` / `Build Signer URI` (`https://github.com/Hexalith/Hexalith.FrontComposer/.github/workflows/release-publish.yml@refs/heads/main`
  or `@<candidate>`), `Build Signer Digest` equal to `candidate`, `Build Config URI` naming
  `.github/workflows/release.yml`, `Source Repository URI` `https://github.com/Hexalith/Hexalith.FrontComposer`,
  `Source Repository ID` / `Owner ID` (decimal strings stringified from GitHub REST API integer IDs,
  OIDs `.1.15`/`.1.17`), `Source Digest` equal to `candidate`, `Source Ref`
  `refs/heads/main`, `Runner Environment` `github-hosted`, and `Run Invocation URI`
  `https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/<run_id>/attempts/<run_attempt>`.
  It then decodes `dsseEnvelope.payload` as an in-toto Statement v1 and requires
  `statement._type == "https://in-toto.io/Statement/v1"`, `statement.subject[*].{name,digest.sha256}`
  unique and matching the `asset_name`-sorted expected `.nupkg` package set (`.snupkg` symbols are
  bound by the sealed manifest rather than attestation subjects), and
  `statement.predicateType == "https://slsa.dev/provenance/v1"`. The signed predicate matches the live
  GitHub `https://actions.github.io/buildtypes/workflow/v1` schema pinned by a captured live golden
  bundle from `actions/attest@f7c74d28…` running `workflow_dispatch` → `workflow_call` on
  `ubuntu-24.04`: `buildDefinition.externalParameters.workflow.{repository,ref,path}` equals
  `https://github.com/Hexalith/Hexalith.FrontComposer`, `refs/heads/main`, and
  `.github/workflows/release.yml` (allowing the exact `workflow_dispatch` `inputs` projection observed
  in the captured golden bundle); `buildDefinition.internalParameters.github` equals
  `{event_name:"workflow_dispatch", repository_id:"<decimal string>",
  repository_owner_id:"<decimal string>", runner_environment:"github-hosted"}` (stringified from REST
  API integer IDs);
  `buildDefinition.resolvedDependencies` binds `git+https://github.com/Hexalith/Hexalith.FrontComposer@refs/heads/main`
  with `digest.gitCommit == candidate`; `runDetails.builder.id` matches the pinned live runner/builder
  URI from the captured golden bundle (`https://github.com/actions/runner/github-hosted`, distinct from
  the Fulcio `Build Signer URI` verified above); and `runDetails.metadata.invocationId` equals
  `https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/<run_id>/attempts/<run_attempt>`.
  GitHub repository/OIDC spelling is byte-exact here and is distinct from the lower-case internal
  repository identity of AD-3. The `production` environment approval is authenticated separately by
  AD-18/AD-9; it is not invented as a predicate field. Missing, duplicate, differently located, or
  extra signed identity/subject data fails closed. A live captured golden bundle from the exact
  `actions/attest` and verifier commits must be committed under `tests/ci-governance/fixtures/` before
  G-8 conformance closes.

  4. **Prepare, seal, verify, classify → `NuGet/login` → collision recheck → `publication-started-*` →
     publish → terminal `if: always()` `release-publisher-evidence-*`:** pinned owner-controlled code
     prepares and seals manifest v4 from the authenticated descriptor and evidence, performs the
     complete AD-9 offline/live/classification gate, and requires `publish_authorized=true`. Only then
     may the AD-18 `NuGet/login` exchange occur. The publisher job uses the constant concurrency group
     `concurrency: {group: governed-release-nuget-production, cancel-in-progress: false}` (requiring
     zero candidate inputs into `release-publish.yml`). Immediately after `NuGet/login` and before its
     first external side effect, it rechecks that no matching tag, Release, asset, or NuGet version
     exists; uploads `publication-started-<run_id>-<run_attempt>` per AD-15; creates a draft GitHub
     Release, uploads and verifies the complete collision-checked asset set, pushes and verifies
     packages only through `https://api.nuget.org/v3/index.json`, and publishes the draft exactly once.
     Finally, as the terminal `if: always()` step of `publish-publication-candidate` (after publication
     succeeds OR after any earlier step fails), pinned owner code uploads
     `release-publisher-evidence-<run_id>-<run_attempt>` per AD-15. The successful Release
  is non-draft and immutable, and its tag resolves exactly to the AD-13 candidate; an abandoned draft
  or any incomplete tag/asset/package state is `partial-publish-incident`. Candidate-derived GitHub
  assets are byte-identical to descriptor files. Mandatory durable assets additionally include the raw
  `publication-candidate-<run_id>-<run_attempt>.zip` archive, `publication-candidate.json`, the raw
  `dependency-release-handoff.json`, final `release-evidence.json`, and exactly one of
  `provenance-attestation.json` when attested or `attestation-fallback-authorization.json` when fallback
  is approved; their names share the same combined ASCII case-insensitive uniqueness check.
  NuGet.org packages may
  differ only because repository
  signing adds the root
  `.signature.p7s`: verification requires a valid repository signature, AD-7 ZIP-scan cleanliness on the
  downloaded `.nupkg`, and exact member-set and raw-uncompressed-byte equality (using normalized POSIX
  entry names, rejecting duplicate entries) for every entry other than root `.signature.p7s`; any other
  addition/removal/content drift is an incident.
  Builder/publisher job topology and a hostile candidate that attempts credential access are mandatory
  contract fixtures. The Builds and Release owners must accept the exact Builds actions revision, and it must enter AD-16 lineage before selection.

```mermaid
flowchart LR
    G[C# Governance tests] -->|invokes and asserts| E[eng/dependency_graph.py]
    H[eng/dependency_handoff.py] --> E
    PC[eng/publication_candidate.py] --> H
    P[eng/release_prepublish.py] --> M[eng/release_evidence.py]
    P --> C[eng/release_contract.py]
    P --> RC[eng/release_compatibility.py]
    M --> E
    M --> H
    E --> POL[(eng/dependency-graph-policy.json)]
    H --> POL
    W[eng/workflow_source_closure.py]
    D[eng/release_disposition.py]
```

## Consistency Conventions

| Concern | Convention |
| --- | --- |
| Repository identity | Lowercase `github.com/owner/repository`; active-policy closed-world map; Builds identity is `github.com/hexalith/hexalith.builds`. |
| Builds identities | Resolve the catalog from its unique depth-1 Builds identity edge. CI seals its own execution pin in the CI handoff. Release binds its accepted Builds actions to `builds_execution_sha`. The publisher signs under the separate FrontComposer workflow commit. |
| Git identity | Full lowercase 40-hex commit IDs; no abbreviations or symbolic revisions; the all-zero OID is never a valid commit in any evidence member. |
| Paths | ASCII relative POSIX paths, byte-exact; no absolute, backslash, empty, dot, `..`, leading `-`, `:`, or control segments. |
| Catalog identity | SHA-256 of raw committed blob bytes; optional marker represented as JSON `null`. |
| File and artifact digests | Use the original Git blob, downloaded CI archive or extracted member bytes identified by the field. |
| Structured digests and seals | Use AD-5 canonical JSON for the projection defined by each schema. The graph projects `schema`, `root`, `edge_count` and the ordered `edges`. The AD-14 manifest seal projects all top-level members except `seal`. |
| Timestamps | Exactly `YYYY-MM-DDTHH:MM:SSZ` in UTC with second precision; offsets, fractional seconds, leap seconds, and alternate spellings are rejected. |
| Evidence envelopes | Every GOV-1 evidence object, including `hexalith.publication-candidate.v1`, `hexalith.publication-started.v1`, `hexalith.publisher-result.v1`, `hexalith.release-evidence.v4`, `hexalith.release-verification-handoff.v3`, `hexalith.release-verification-handoff-deferred.v1`, `hexalith.release-evidence-recovery.v1`, and `frontcomposer.release-ledger-record.v2`, is closed and duplicate-rejecting; raw member SHA-256 is the identity consumers record, while an internal `evidence_digest` is a producer self-check only. |
| Artifacts | `<base>-<run_id>-<run_attempt>` zip archives (`dependency-release-handoff-*`, `publication-candidate-*`, `publication-started-*`, `release-publisher-evidence-*`, `release-verification-handoff-*`, `release-ledger-record-*`); exactly one run/artifact-ID/name/digest match per authenticated run. |
| Errors | Fail closed with owner repository/commit/path, selected repository/commit, catalog path when applicable, and the precise mismatch. |
| Commands | Governance uses FrontComposer-owned static argv from active policy. Candidate commands execute only in the secretless AD-19 builder; the publisher uses literal owner-controlled argv/API fields and never interprets candidate text as code. |
| Evidence hygiene | Evidence holds public repository metadata and hashes only; tokens, environment dumps, and `secrets.*` never enter evidence or step summaries. |

## Executable Policy Authority and Closed Registry Shape

`eng/dependency-graph-policy.json` governs catalog semantics, owner profiles, build dispositions and commands, evaluator authorizations, and resource limits. G-8 additionally requires `release_owner_logins` (closed `list[str]` of ordinally sorted, unique nonempty ASCII-lowercase GitHub logins, failing closed on uppercase or case-colliding entries; optional closed sibling `release_owner_user_ids: {lowercase_login: positive_safe_int}` when immutable user IDs are pinned; all runtime membership comparisons match `api_login.lower()`), `attestation_capability` (`supported` or `unsupported`), `nuget_user` (required NuGet.org OIDC account identifier, asserted equal to literal `NuGet/login` `with.user`), `release_package_ids` (closed sorted NuGet package ID inventory), `release_implementation_action_paths` (sole authoritative closed AD-16 qualifying Builds action path set), AD-7 archive `resource_limits` keys, and the `incident_recovery` evaluator. These target controls require parser support, reviewed policy and prior-base activation. The checked-in policy does not yet supply them.

The semantic registry is closed: every Builds selector owner in the defined graph resolves to exactly
one named profile; every referenced profile exists with a closed, schema-valid contract; baseline
catalog structure, central-package ownership, import/marker rules, and owner-specific requirements are
explicit rather than implementation defaults; required package rows are unique, unconditional,
authoritative, nonempty, and protected from `Update`, `Exclude`, `Remove`, conditional shadowing, or
inline consumer override; exact commits and fingerprints are evidence only.

The module build registry is closed: every governed target identity has exactly one explicit `build`
(literal argv, working solution, Builds contract source of `edge-tree` or `self`) or `evidence-only`
disposition. Missing, duplicate, or unknown identities/dispositions fail closed. Changing any registry
row follows AD-12 delayed activation and requires policy/Governance fixtures.

## Stack

Refreshed against live upstream and the November 29 (`3534155e`) checkout. Golden fixtures pin behavior. CI and protected workflows invoke system `python3` without runtime installs (AD-12), so every GOV-1 Python module must remain compatible with Python `3.12+` standard library.

| Name | Observed version |
| --- | --- |
| Git | 2.53.0 local (upstream 2.56.1; plumbing unchanged) |
| Python | 3.12.3 on GitHub-hosted `ubuntu-24.04` runners; 3.14.4 local (upstream 3.14.10 / 3.15.2; 3.12+ standard-library `json`, `hashlib`, `subprocess` required) |
| .NET SDK | 11.0.100 GA with `rollForward: latestPatch`, from the FrontComposer root `global.json`. |
| GitHub Actions | GitHub.com only on GitHub-hosted `ubuntu-24.04`: `actions/upload-artifact` v7.0.1 pinned at `043fb46d1a93c77aae656e7c1c64a875d1fc6a0a` (upstream v7.0.2; v4+ immutable artifacts, unique names per run, `archive: true`; v4+ unsupported on GHES); `actions/attest` v4.2.0 pinned at `f7c74d28b9d84cb8768d0b8ca14a4bac6ef463e6` (upstream v4.2.2); `NuGet/login` v1.2.0 pinned at `8d196754b4036150537f80ac539e15c2f1028841` (OIDC 1-hour NuGet key exchange); `job.workflow_*` contexts (not on GHES) |
| Git object format | SHA-1 (required by v1; fail closed otherwise) |

## Structural Seed

This is the target structure after the GOV-1 split implementation gate passes. It is not a claim that
the brownfield HEAD already implements v4, handoff v3, the closed ledger, or incident recovery; the
current-to-target deltas remain mandatory nonconformance-register rows under Deferred.

```text
eng/
  dependency_graph.py            # collect, normalize, validate, diff, acquire, materialize, digest v1 graphs
  dependency-graph-policy.json   # identities, profiles, builds, limits, evaluators, owners, attestation capability
  dependency_handoff.py          # AD-13/AD-15 handoff producers, verifiers, draft-evaluator, source proof
  publication_candidate.py       # AD-7/AD-19 publication-candidate.v1 descriptor & ZIP boundary (brownfield; G-8 cutover updates domain-release.yml check)
  workflow_source_closure.py     # static exact-blob workflow/composite-action closure
  release_contract.py            # select-ci and exact-SHA dispatch authentication, Builds/manifest contracts
  release_prepublish.py          # prepare/seal orchestration, env-to-argv plumbing
  release_evidence.py            # manifest v4 producer/sealer/verifier; legacy v2/v3 audit; classification/fallback
  release_disposition.py         # current post-release classifier; superseded by the AD-15 closed ledger producer
  release_compatibility.py       # package compatibility checks consumed by release evidence
.github/workflows/
  ci.yml                         # dependency-governance job: diff, affected builds, AD-13 handoff
  quality.yml                    # Gate 2b Governance + tests/eng suites; deny-only precondition for select-ci (AD-13)
  release.yml                    # authenticate exact dispatch, pre-call policy check, build candidate, emit AD-15 handoff
  release-publish.yml            # protected FrontComposer job, pinned Builds actions, publisher artifacts, NuGet/login
  release-evidence.yml           # workflow_run post-release verification and ledger record
  release-incident-preservation.yml # candidate-free reserved-namespace incident evidence writer
  gov1-conformance.yml           # read-only ubuntu-24.04 workflow publishing G-8 conformance review reports
tests/eng/
  test_dependency_graph.py       # synthetic committed-object graphs and hostile inputs
  test_dependency_handoff.py     # handoff shapes, authentication, deferred sentinel
  test_publication_candidate.py  # publication-candidate.v1 descriptor, archive cap & hostile-ZIP fixtures
  test_workflow_source_closure.py # conditional/composite/cycle/limit/checkout-injection closure fixtures
  test_release_evidence_v2.py    # manifest v2/v3 audit + v4 preparation, seal, fallback digest, drift
  test_release_prepublish.py     # prepare/seal orchestration
  test_release_contract.py       # select-ci and Builds identity contracts
  test_release_disposition.py    # disposition and ledger record
tests/ci-governance/fixtures/    # current manifest fixtures; live actions/attest golden bundle & split-phase fixtures land with G-8
```

| Named identifier | Meaning |
| --- | --- |
| `BUILDS_EXECUTION_SHA` / `HEXALITH_BUILDS_EXECUTION_SHA` / `builds-execution-sha` / checkout `ref:` | The AD-13 execution-SHA equality set; all the same literal. |
| `.hexalith/builds-execution/` | Exact-SHA Builds checkout hosting local actions in `ci.yml`/builder only (forbidden in protected/post-release/recovery workflows). |
| `DEPENDENCY_RELEASE_HANDOFF`, `RELEASE_EVALUATOR` | Paths of the authenticated CI handoff and matched release evaluator consumed by preparation. |
| `attestation-fallback-request` | Run-bound workflow-dispatch request; authority comes only from the exact production deployment review comment. |
| `HEXALITH_RELEASE_PUBLISH_ENABLED` | FrontComposer repository variable. A disabled value denies publication. Its value alone grants no publication authority. |
| `NUGET_USER` / `nuget_user` | Authorized NuGet.org OIDC account identifier; required in prior-base policy (`nuget_user`) and asserted equal to literal `NuGet/login` `with.user` in pre-authorized `release-publish.yml`, never read from a mutable repo variable. |
| `.github/release-evidence-recovery.json` | Push-triggered recovery input (`hexalith.release-evidence-recovery.v1`, single-purpose PR on `main`) for post-release verification. |

```mermaid
flowchart TD
    CI[ci.yml push on main] -->|dependency-release-handoff run-attempt| REL[release.yml workflow_dispatch]
    Q[quality.yml push on main] -->|deny-only success precondition, same head| REL
    REL -->|select-ci, verify-ci live| REL
    REL -->|exact candidate| B[read-only builder in release.yml]
    B -->|authenticated publication candidate| PUB[protected release-publish.yml]
    PUB -->|pinned owner actions and verified bytes| EXT[GitHub Release + NuGet]
    REL -->|release-verification-handoff run-attempt, if always| POST[release-evidence.yml workflow_run]
    POST -->|re-authenticates CI artifact| CI
    POST -->|re-authenticates publication candidate and published bytes| EXT
    POST --> LED[(ledger record + REL-AI-1 ledger)]
```

## Capability → Architecture Map

| Capability / Area | Lives in | Governed by |
| --- | --- | --- |
| Exact graph collection | `eng/dependency_graph.py` | AD-1–AD-5, AD-7 |
| Semantic catalog compatibility | Python graph engine; C# Governance consumes its result | AD-2, AD-3, AD-6, AD-12 |
| Pointer-change review/build proof | `.github/workflows/ci.yml` + `quality.yml` | AD-1, AD-8, AD-10, AD-12 |
| CI-to-release handoff | `eng/dependency_handoff.py` + `eng/release_contract.py` + `release.yml` | AD-8, AD-12, AD-13, AD-18 |
| Evaluator trust/closure | active policy + `eng/workflow_source_closure.py` | AD-12, AD-13, AD-16 |
| Release-to-verifier handoff | `eng/dependency_handoff.py` + `eng/release_disposition.py` + `release-evidence.yml` | AD-12, AD-15, AD-18 |
| Sealed dependency/workflow provenance | `eng/release_evidence.py` + `eng/release_prepublish.py` | AD-4, AD-5, AD-9, AD-14, AD-17 |
| Manifest migration and legacy audit | `eng/release_evidence.py` + fixtures | AD-9, AD-14, AD-17 |
| Exact-object acquisition | CI temporary bare stores | AD-3, AD-7, AD-10 |
| External catalog marker | BUILD-CAT-1 in Hexalith.Builds | AD-6 |
| External reusable workflow contract | Hexalith.Builds issue 17 accepted lineage | AD-13, AD-15, AD-16 |
| Split build/publication privilege boundary | FrontComposer `release.yml` and `release-publish.yml`, `eng/publication_candidate.py`, authenticated candidate & publisher artifacts, owner-accepted Builds actions | AD-13, AD-15, AD-18, AD-19 |

## Deferred

- **Historical transitive graph:** a schema after v1 may traverse below depth 2 only after legacy
  identity/object resolution, traversal budgets, unresolved-edge policy, and migration fixtures are
  approved. Reopen trigger for Git SHA-256 object support: Git 3.0 GA or GitHub hosting sha256
  repositories; SHA-1 collision risk is accepted for v1 (catalog bytes are additionally SHA-256-bound).
- **Mandatory catalog marker:** BUILD-CAT-1 owns the marker and canonical catalog contract; absence
  remains valid until supported selectors migrate and a separate approval changes AD-6.
- **Runtime identity and closure recomputation.** AD-12/13 require runtime authentication of the actual FrontComposer publisher commit and blob. General runtime closure recomputation and additional workflow-context observations remain deferred until Builds provenance is consumed.
- **Repository-control hardening:** candidate/evaluator code may execute only in the secretless builder;
  protected publication and post-release classification execute exact owner-controlled closure bytes.
  The repository supplies `.github/CODEOWNERS` for workflow and policy paths. The November 19 credential
  record reports no effective `main` ruleset and admin bypass in `production`. The Release Owner must
  establish and verify: (a) `production` environment protection (`can_admins_bypass: false`, nonempty
  `required_reviewers`, `protected_branches: false`, `custom_branch_policies: true` with exact single
  policy `{"name": "main", "type": "branch"}` and zero tag policies, `prevent_self_review: true`
  whenever `len(release_owner_logins) >= 2`), and (b) a no-bypass `main` ruleset enforcing
  pull-request-only changes (no direct push, no force-push or deletion, merge-commits-only
  `allowed_merge_methods: ["merge"]` disabling squash/rebase/fast-forward merges) and
  required CI/Governance/conformance checks. When `len(release_owner_logins) == 1` (single-owner
  repository, where GitHub rejects PR self-approval with HTTP 422), the `main` ruleset enforces
  GitHub Rulesets rule `{"type": "required_signatures"}` with `required_approving_review_count: 0` and
  `require_code_owner_review: false` (no custom GitHub App or bot key required); once
  `len(release_owner_logins) >= 2`, the ruleset must also require `required_approving_review_count >= 1`
  and `require_code_owner_review: true`. Record the effective protection and revisit whenever the
  ruleset or `release_owner_logins` changes.
- **Incident preservation and recovery.** On November 17 the owner approved the revised runbook and its tabletop (confirmed by the November 29 digest-bound replacement receipt), including targets of 15 elapsed minutes to acknowledge and 60 to contain from detection. GOV-I remains in review. Story 17.8 must independently verify immutable incident preservation. AD-15 requires verified evidence before retry, investigation of cause, complete external-effect inventory, NuGet.org Trusted Publishing policy disablement/revocation (plus legacy credential rotation where exposure is possible), independent verification and a separate Release Owner re-enable decision. Automatic incident-issue creation remains deferred. [Runbook approval](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#revised-runbook-approval-and-verification-confirmation--2026-11-29)
- **Source review and conformance.** GOV-SRC-1 reconciled the parent architecture, FC-DEP-1, the G2 request, the GOV-1 story and the PRD on November 16. GOV-ACCEPT-2 requires fresh review of the exact source digests after changes. Prove the register’s eight closure bundles on the selected topology: accepted Builds actions and delayed activation, the two FrontComposer workflow roles, removal of publication privileges from the builder, archive authentication and hostile-candidate proof, handoff-v3/ledger migration, candidate-free final classification/publication, a pinned verifier, and rejection of duplicate destination asset names. The GOV-ACCEPT-1/2 owner decisions stay open. [Source digest record](../tickets/epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/story-i-gov-src-1-reconcile-publication-governance-sources-plan.md#source-digests-after-the-2026-11-29-readiness-reconciliation)

  The named **GOV-1 split implementation gate** passes only when
  CI retains `gov-1-split-publication-conformance.json` as a run-bound artifact containing duplicate-
  rejecting AD-5 canonical schema `frontcomposer.gov1-split-conformance.v1`, exactly
  `{schema, spine_sha256, frontcomposer_commit, builds_commit, policy_commit, policy_sha256,
  caller_blob_sha256, publisher_blob_sha256, register_sha256, validator, checks, reviewer_reports,
  evidence_runs}`. Commits and hashes
  are strict lowercase 40-/64-hex and bind the final spine bytes, the selected owner-accepted Release
  Builds actions commit (`builds_commit`, matching `builds_execution_sha` in the Release closure and
  independent of CI's `domain-ci.yml` pin when CI and Release pins differ per AD-13), the active
  policy, the tested/reconciled FrontComposer implementation commit (`frontcomposer_commit`), the
  Release caller blob (`caller_blob_sha256`, raw Git blob SHA-256 of `.github/workflows/release.yml` at
  `frontcomposer_commit`), the Release publisher blob (`publisher_blob_sha256`, raw Git blob SHA-256 of
  `.github/workflows/release-publish.yml` at `frontcomposer_commit`), and the updated nonconformance
  register. `frontcomposer_commit` is the tested implementation
  commit before the later protected PR that records the evidence coordinates. `validator` is exactly
  `{path:"eng/validate_gov1_conformance.py", blob_sha256, command, required_check}` with command
  `python3 eng/validate_gov1_conformance.py verify --packet evidence/gov-1-split-publication-conformance.json --live`
  and required check `GOV-1 split conformance`. The command's packet path is a temporary download
  location. The source of record is the authenticated CI artifact.

  A run projection used below is exactly
  `{repository, workflow_path, run_id, run_attempt, job_name, head_sha, event, conclusion}` with safe-
  integer coordinates, exact workflow/job names, 40-hex head, a closed GitHub event string expected by
  the validator, and a known AD-15 conclusion. Exact allowed `(workflow_path, job_name, event)` tuples
  are: `ci.run` → `(.github/workflows/ci.yml, dependency-governance, push)`; `gate_frozen_release.run`
  → `(.github/workflows/release.yml, emit-verification-handoff, workflow_dispatch)`; `verification.run`
  → `(.github/workflows/release-evidence.yml, verify-published-release, workflow_run)`;
  `hostile_candidate.run` → `(.github/workflows/ci.yml, dependency-governance, pull_request)` (with
  `head_sha` equal to GitHub Actions API `workflow_run.head_sha`, the 1-parent PR branch tip whose sole
  parent is `frontcomposer_commit`, not a 2-parent merge commit); `checks[*].producer` →
  `(.github/workflows/ci.yml, dependency-governance, push)` or `(.github/workflows/quality.yml,
  build-and-test, push)` (or the hostile-candidate tuple above for the hostile check); and
  `reviewer_reports[*].producer` → `(.github/workflows/gov1-conformance.yml, publish-review-reports,
  workflow_dispatch)`. An artifact projection is exactly
  `{artifact_id, artifact_name, archive_sha256, member_path, member_sha256}` with a positive safe-
  integer ID, run-bound name, safe relative path, and strict hashes. `checks` is ordinally name-sorted
  unique `{name, command, producer, source_artifact, output_path, output_sha256, conclusion}`;
  `producer` and `source_artifact` are the authenticated projections above, `output_path` is below
  the ignored `evidence/gov-1-split-publication-conformance/` scratch directory.
  The verifier downloads the named archive, verifies its archive digest, and compares the raw member
  bytes with both `source_artifact.member_sha256` and `output_sha256`. Commands must be literal entries in the validator's closed allowlist and
  include the Governance/static suite, schema fixtures, hostile-candidate credential test, and full
  package/repository verification, all with `conclusion: success`.

  `reviewer_reports` is ordinally lens-sorted unique
  `{lens, path, sha256, sidecar_path, sidecar_sha256, producer, report_source, sidecar_source}` for
  rubric, current-technology, adversarial, security, and code-drift lenses. `producer` is an
  authenticated run projection and each source is an artifact projection; their archive coordinates
  match. Retrieve both distinct members into the temporary `path` and `sidecar_path` and verify their hashes. The duplicate-
  rejecting sidecar schema `frontcomposer.gov1-review.v1` is exactly `{schema, header, report_sha256}`;
  `header` is exactly
  `{schema:"frontcomposer.gov1-review-header.v1", lens, spine_sha256, frontcomposer_commit,
  builds_commit, policy_sha256, verdict, critical, high, reviewer_run}`. The Markdown report's first
  line is exactly `<!-- bmad-review:<unpadded-RFC4648-base64url-AD-5-canonical-header> -->` (no `=`
  padding, matching AD-9); the sidecar header and parsed
  line must byte-match, `report_sha256` equals the report bytes, the sidecar identity members equal the
  packet, `reviewer_run` equals `producer`, and every sidecar requires `verdict:"PASS"`, zero critical,
  and zero high. `evidence_runs` is exactly
  `{ci, hostile_candidate, gate_frozen_release, verification}`. `ci` is
  `{run, handoff_artifact}`. `hostile_candidate` is exactly
  `{run, base_commit, fixture_sha256, fixture_tree_sha256, candidate_probe, publication_started,
  external_effects}` with successful run,
  `candidate_probe:"credential-unavailable"`, false marker, and empty array. `gate_frozen_release` is
  exactly `{run, handoff_artifact, publish_gate_variable, publisher_conclusion,
  publication_started, published, external_effects}` with successful run (`run_attempt == 1`), JSON
  string `"false"` (never a boolean), `"skipped"`, boolean `false`, boolean `false`, and empty array.
  `verification` is exactly `{run, release_run, ledger_artifact, disposition, incident}` with
  successful run, `release_run` as the exact 4-member coordinate projection
  `{repository, workflow_path, run_id, run_attempt}` matching `gate_frozen_release.run`,
  `ledger_artifact` as the closed artifact projection naming `verification.run`'s
  `release-ledger-record-<run_id>-<run_attempt>` artifact and its `release-ledger-record.json` member,
  `"gate-frozen"`, and `null`. The pinned validator authenticates each run/job and artifact
  through live GitHub APIs, recomputes every retained CI output hash, and queries GitHub Release and NuGet
  to validate the empty external-effect arrays; a successful hostile test means denial was observed,
  never that candidate code reached authority.

  The equality map is mandatory and **stage-scoped** so distinct active-policy CI and Release Builds
  pins remain valid under AD-13:
  - **Shared candidate and policy bindings:** `ci.run.head_sha`, every non-hostile check producer head,
    `gate_frozen_release.run.head_sha`, `verification.run.head_sha`, and every reviewer producer head
    equal `frontcomposer_commit`. The hostile-candidate check row's `producer.head_sha` equals
    `evidence_runs.hostile_candidate.run.head_sha`. Both handoffs (`ci.handoff_artifact` →
    `dependency-release-handoff.json` and `gate_frozen_release.handoff_artifact` →
    `release-verification-handoff.json`) name candidate `frontcomposer_commit` and active policy
    `dependency_policy.{commit, sha256} == {policy_commit, policy_sha256}` (with
    `policy_commit == revisions.base` in the CI handoff). Non-hostile checked outputs that emit
    candidate or policy projections name `frontcomposer_commit` and `policy_commit`/`policy_sha256`;
    the hostile-candidate check output names `base_commit == frontcomposer_commit` and
    `head_sha == evidence_runs.hostile_candidate.run.head_sha`. Each source artifact belongs to its
    row's producer.
  - **CI stage (`evidence_runs.ci` → CI evaluator):** `ci.run` is the authenticated push run of
    `.github/workflows/ci.yml` on `main` at `frontcomposer_commit`; `ci.handoff_artifact` belongs to
    `ci.run` and its `member_sha256` equals the raw `dependency-release-handoff.json` bytes; its
    4-member-caller `evaluator` authenticates against `evaluator_authorizations.ci` in the active
    policy (with `caller.commit == frontcomposer_commit`, `caller.workflow_path == .github/workflows/ci.yml`,
    and `reusable.commit` in AD-16 lineage). CI's `evaluator.reusable.commit` and
    `evaluator.caller.blob_sha256` are bound to the CI stage and are **not** required to equal the
    packet's Release `builds_commit` or Release `caller_blob_sha256`.
  - **Release stage (`evidence_runs.gate_frozen_release` → Release evaluator):**
    `gate_frozen_release.run` is the authenticated `workflow_dispatch` run (`run_attempt == 1`) of
    `.github/workflows/release.yml` on `main` at `frontcomposer_commit`;
    `gate_frozen_release.handoff_artifact` belongs to `gate_frozen_release.run`, binds
    `ci_handoff.{run_id, run_attempt, evidence_sha256}` to `evidence_runs.ci` (with
    `evidence_sha256 == ci.handoff_artifact.member_sha256`), and authenticates its 4-member-caller
    `evaluator` against `evaluator_authorizations.release` in the active policy:
    `evaluator.caller.commit == frontcomposer_commit`,
    `evaluator.caller.blob_sha256 == caller_blob_sha256`, `evaluator.reusable` is FrontComposer
    `.github/workflows/release-publish.yml` at `frontcomposer_commit` with
    `evaluator.reusable.blob_sha256 == publisher_blob_sha256` matching the policy-authorized
    blob hash, `evaluator.actions` contains every path in the active policy's sole authoritative
    `release_implementation_action_paths` allowlist (AD-16), and every such Builds action pin equals
    `builds_commit`.
  - **Verification stage (`evidence_runs.verification` → authenticated Release attempt):**
    `verification.run` is the authenticated `workflow_run` execution of
    `.github/workflows/release-evidence.yml` at `frontcomposer_commit` triggered by
    `gate_frozen_release.run`; `verification.release_run` equals the exact 4-member coordinates
    `{repository, workflow_path, run_id, run_attempt}` of `gate_frozen_release.run`;
    `verification.ledger_artifact` belongs to `verification.run` and its `member_sha256` equals the
    raw `release-ledger-record.json` bytes; the ledger's verifier `evaluator` authenticates
    independently against `evaluator_authorizations.post_release` in the active policy at
    `verification.run.head_sha^1` (not required to equal `builds_commit`, `caller_blob_sha256`, or
    `packet.policy_commit`); and the authenticated ledger record binds
    `candidate == frontcomposer_commit`, `publish_gate_variable: "false"`, `disposition: "gate-frozen"`,
    `incident: null`, AD-18 `actors.environment` with `review_state: "not-requested"` and
    `approvers: []`, and compliant AD-18 `environment_protection` (`can_admins_bypass: false`,
    nonempty `required_reviewers`, `protected_branches: false`, `custom_branch_policies: true`,
    `policies: [{"name": "main", "type": "branch"}]`).
  - **Hostile-candidate stage (`evidence_runs.hostile_candidate`):** the hostile run head is a commit
    whose sole parent is `base_commit == frontcomposer_commit`, and `git diff-tree` proves the only
    changed paths are below `tests/ci-governance/fixtures/hostile-candidate/` with the exact
    `fixture_tree_sha256`; its fixture file equals `fixture_sha256`.

  A **passing positive fixture** whose active-policy-authorized CI and Release Builds pins differ,
  alongside mixed-FrontComposer, Builds, policy, caller, producer, artifact, and hostile-base negative
  packets, are mandatory fixtures.

  The register hash must name an updated register in which every row required above is closed with
  evidence. Retain the canonical packet, raw check outputs, five reports and their sidecars in CI
  for the scheduled approval window plus a review margin. The approval protocol follows
  `len(release_owner_logins)` in the packet's active policy (mirroring AD-15 and AD-18):
  - **Multi-owner (`len(release_owner_logins) >= 2`):** The first protected-main PR changes only the
    owning Story 17.10 spec. Record the tested commit, spine and policy identities, commands and
    counts, authenticated producing workflow/run/attempt/job, packet artifact ID and member path,
    archive and packet SHA-256 values, and the coordinates and hashes for the required source
    members. The required live check (`GOV-1 split conformance`) downloads and authenticates the
    packet and every referenced artifact and member against those coordinates. An expired artifact,
    changed bytes or mixed attempts fails. The packet author must be distinct from its approving
    Release Owner. The approval body is exactly the AD-5 canonical JSON of
    `{schema:"frontcomposer.gov1-conformance-approval.v1", packet_sha256, spine_sha256,
    frontcomposer_commit, builds_commit, decision:"accepted", signer}` with no surrounding text. The
    API review user equals `signer` in the packet policy's `release_owner_logins`, state is
    `APPROVED`, and it covers the unchanged non-squashed head merged through protected `main`. After
    that merge, pinned validator tooling opens a distinct protected-main projection PR appending the
    authenticated review coordinate to the owning spec as exact
    `frontcomposer.gov1-conformance-approval-record.v1` `{schema, packet_sha256, approving_review}`;
    `approving_review` is `{repository, pull_number, head_sha, review_id, state, submitted_at}` from
    the authenticated first-PR API response. At the second PR, fetch the original packet, raw outputs
    and five report/sidecar pairs again, repeat their provenance, identity and byte checks against
    the first PR's unchanged record (a previous green check cannot replace this retrieval), pass
    required check `GOV-1 conformance approval projection`, and merge unchanged without squash/rebase
    through the no-bypass ruleset.
  - **Single-owner (`len(release_owner_logins) == 1`):** Because GitHub rejects PR self-approval
    (HTTP 422) from a sole contributor and no custom GitHub App secret is required, the gate uses
    **one** non-squashed protected-main PR changing only the owning Story 17.10 spec. That PR records
    the same tested commit, spine/policy identities, commands/counts, artifact coordinates/hashes, and
    the canonical AD-5 `frontcomposer.gov1-conformance-approval.v1` payload above with `signer` equal
    to the sole member of `release_owner_logins`. Every commit in that PR (`M^1..M^2`, including
    `pr.head.sha`) must carry a GitHub-verified signature (`verification.verified == true`,
    `verification.reason == "valid"`, and `author.login.lower() == committer.login.lower() ==
    signer.lower()`, explicitly excluding `web-flow` auto-signing on PR commits), and after merge
    through merge-commits-only `main`, verification authenticates the 2-parent merge commit `M` via
    `GET /repos/<owner>/<repo>/commits/<M>/pulls` confirming `M^2 == pr.head.sha` and
    `M.verification.verified == true` (accepting `M.committer.login == "web-flow"` or `signer` on
    `M`). The required live `GOV-1 split conformance` check downloads and authenticates the
    original CI packet, raw check outputs, and five reviewer report/sidecar pairs against those
    coordinates, verifies `len(release_owner_logins) == 1` and the GitHub-verified commit signatures
    on every commit of the unchanged PR head, and must succeed before the PR merges unchanged without
    squash/rebase through the no-bypass `main` ruleset; no second projection PR is required in
    single-owner mode.

  After expiry, the merged spec identifies the historical decision; any required new verification
  needs a fresh complete qualification and reviews. Only when the applicable single- or multi-owner
  protocol completes does the implementation gate pass. Direct push, squash/rebase, unsigned or
  unverified single-owner commits, stale or forged review data, a stale spine hash,
  unavailable/expired source evidence, missing run or raw check output, or any open row fails the
  gate. Release remains ineligible until this exact gate and the other Adoption conditions pass.
- **Network ceilings and diagnostic retention:** acquisition is bounded only by the trusted remote set
  and the job `timeout-minutes`; run artifacts expire on platform retention and only the ledger and
  GitHub Release assets are durable. Per-remote byte/time ceilings and long-term diagnostic archival are
  not decided.
- **Deployment/provider topology:** GOV-1 adds no runtime service or infrastructure. It runs inside
  the existing CI and governed release environments; environment/provider design remains owned by FR-24.
