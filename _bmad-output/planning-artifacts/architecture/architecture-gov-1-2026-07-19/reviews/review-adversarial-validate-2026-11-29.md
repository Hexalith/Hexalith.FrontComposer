# Adversarial Divergence Review — `ARCHITECTURE-SPINE.md` (`GOV-1`)

- **Reviewer Role:** Adversarial Divergence (`finalize_reviewers[1]`)
- **Date:** 2026-11-29
- **Target Spine:** [`ARCHITECTURE-SPINE.md`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md) (1,652 lines, `updated: 2026-11-29`)
- **Verdict:** **FAIL** — **16 findings** (**3 Critical**, **7 High**, **5 Medium**, **1 Low**)

---

## Executive Summary

The spine has strong foundations in canonicalization (AD-5), URL normalization (AD-3), disposition precedence ordering (AD-15), and wire-vs-policy evaluator separation (AD-12/AD-13, whose golden vector hashes verify exactly). However, constructing pairs of independent units one level down that each follow the spine to the letter exposes **16 concrete two-unit incompatibilities** — including **3 Critical** structural holes where conforming producers and consumers cannot interoperate at all:

1. **`ADV-01` (Critical):** No publisher-owned run-bound Actions artifact exists to carry `publication_started=true`, publisher `prepublication_denial`, `release-evidence.json`, or `provenance-attestation.json`/`attestation-fallback-authorization.json` across the `release-publish.yml` failure boundary (where GitHub Actions drops `workflow_call.outputs` and AD-15 Priority 1(e) forces non-`success` exit).
2. **`ADV-02` (Critical):** `hexalith.release-evidence.v4` is declared strictly closed and whole-object-sealed (`seal.hash`), yet AD-17 specifies only 5 GOV-1 members and never defines the complete closed top-level member set.
3. **`ADV-03` (Critical):** AD-9's fallback approval digest references an undefined `package_set_fingerprint`, an open `FALLBACK_INVALIDATION_FILES` list that omits `.github/workflows/release-publish.yml`, and a single-repo `helper_version` (`__version__`) across two separate codebases (`FrontComposer` vs candidate-free `Hexalith.Builds` publisher actions).

| Severity | Count | Finding IDs |
| --- | --- | --- |
| **Critical** | 3 | `ADV-01`, `ADV-02`, `ADV-03` |
| **High** | 7 | `ADV-04`, `ADV-05`, `ADV-06`, `ADV-07`, `ADV-08`, `ADV-09`, `ADV-10` |
| **Medium** | 5 | `ADV-11`, `ADV-12`, `ADV-13`, `ADV-14`, `ADV-15` |
| **Low** | 1 | `ADV-16` |

---

## Critical Findings

### ADV-01 — `[Critical]` Missing Publisher-Owned Run-Bound Marker & Evidence Artifact Across `release-publish.yml` Failure Boundary

- **Spine Citations:** AD-9 (`L318-L321`, `L370-L372`), AD-15 (`L706-L713`, `L789-L801`, `L830-L838`, `L853-L855`, `L883`, `L892-L894`, `L898-L911`, `L936-L938`, `L1022-L1030`), AD-18 (`L1205-L1208`), AD-19 (`L1221-L1228`, `L1298-L1313`), Consistency Conventions (`L1350`).
- **Unit A (`release-publish.yml` protected publisher):** Implements only the four run-bound artifacts named in the spine (`dependency-release-handoff-*`, `publication-candidate-*`, `release-verification-handoff-*`, `release-ledger-record-*`). It exports `publication_started`, `prepublication_denial`, `manifest`, and `attestation` projections via `workflow_call.outputs`, uploads `release-evidence.json` and `provenance-attestation.json`/`attestation-fallback-authorization.json` only as GitHub Release assets during publication, and exits non-zero (`conclusion: failure`) on any pre-publication denial (`live-verification-failed`, `classification-blocked`, etc.) or mid-publication error (as mandated by AD-9 `L321` and AD-15 Priority 1(e) `L883`/`L904-L905`, which classifies a `success` publisher with `publication_started=false` or `published=false` unconditionally as `partial-publish-incident`).
- **Unit B (`release.yml` handoff emitter + `release-evidence.yml` verifier + `release-incident-preservation.yml` recovery):** Obeys AD-15 `L708-L713` (handoff archive contains strictly `release-verification-handoff.json` + `dependency-release-handoff.json`, other files non-normative), reads `needs.release.outputs.*` to populate `release-verification-handoff.v3`, and attempts to authenticate `publication_started=true`, `manifest`, and `attestation` raw bytes even when zero external GitHub Release assets exist or `release-verification-handoff` is missing (`L853-L855`, `L892-L894`, `L908-L911`, `L936-L938`, `L1022-L1030`).
- **Exact Clash / Failure Mode:**
  1. In GitHub Actions, a reusable-workflow job concluding `failure` or `cancelled` **does not propagate `jobs.<id>.outputs` to `workflow_call.outputs` or caller `needs.<id>.outputs`**. Because AD-15 Priority 1(e) forces `publish-publication-candidate` to conclude non-`success` on every publisher-phase `rejected-before-publication` and every mid-publish crash, `release.yml` receives empty outputs: `publication_started` defaults to `false` and `prepublication_denial` becomes `null`. On the pinned regression scenario (`L908-L911`, `L936-L938`: `publication_started=true`, zero external bytes, e.g., first draft-creation request failed before creating any external object), `release-evidence.yml` misclassifies the run as Priority 5 `non-compliant` (or Priority 3 `missing-artifact`) instead of Priority 1 `partial-publish-incident`!
  2. On publisher-phase `rejected-before-publication` after attestation/manifest sealing (`manifest-invalid`, `live-verification-failed`, `classification-blocked`) or on `partial-publish-incident` before Release asset upload, NO GitHub Release exists, yet the spine defines **no** run-bound Actions artifact for `release-evidence.json`, `provenance-attestation.json`, `attestation-fallback-authorization.json`, or the `publication_started` marker. Even if Unit A invents a publisher artifact name to survive job failure, Unit B (strictly obeying AD-15) never looks for it; and if Unit A puts them inside `release-verification-handoff-*`, `release-publish.yml` cannot write to `release.yml`'s workspace and AD-15 `L713` declares extra members non-normative.
- **Tightened Rule:** Specify two closed, publisher-owned run-bound Actions artifacts in AD-15/AD-18/AD-19:
  1. `publication-started-<run_id>-<run_attempt>` (containing closed `hexalith.publication-started.v1` `{schema, release_run, candidate, version, tag, started_at}`), uploaded by `release-publish.yml` **immediately before the first external GitHub Release/NuGet mutation** (after `publish_authorized=true` and `NuGet/login` pre-checks). Presence of this authenticated artifact from the Release run is the authoritative, crash- and handoff-loss-surviving proof of `publication_started=true` for AD-15 Priority 1 and `incident_recovery`.
  2. `release-publisher-evidence-<run_id>-<run_attempt>` (uploaded under `if: always()` in `release-publish.yml` whenever the publisher enters `production`), containing a closed `publisher-result.json` (`{schema, release_run, candidate, prepublication_denial, publication_started, published, github_release_id, manifest, attestation, assets}`) plus the exact publisher-produced `release-evidence.json` and `provenance-attestation.json` / `attestation-fallback-authorization.json` whenever produced. Bind its coordinate/digest in `release-verification-handoff.v3`, and instruct `release.yml`, `release-evidence.yml`, and `release-incident-preservation.yml` to consume it via authenticated Actions Artifact REST download rather than `workflow_call.outputs`.

---

### ADV-02 — `[Critical]` Unspecified Complete Closed Top-Level Schema for `hexalith.release-evidence.v4`

- **Spine Citations:** AD-9 (`L322`), AD-14 (`L687-L700`), AD-17 (`L1069-L1088`), AD-19 (`L1240-L1241`, `L1298-L1300`), Consistency Conventions (`L1349`).
- **Unit A (`Hexalith.Builds` pinned publisher action preparing & sealing `release-evidence.json`):** Constructs `hexalith.release-evidence.v4` from `publication-candidate.v1` with the 5 AD-17 members (`dependency_graph`, `dependency_policy`, `quality_run`, `attestation`, `workflow_provenance`), `seal` (AD-14), plus `{schema, version, candidate, files}` (or `{schema, version, commit, packages, symbols, evidence}`), and computes `seal.hash` over all top-level members except `seal` (AD-14 `L697-L698`).
- **Unit B (`eng/release_evidence.py` offline/live verifier and `release-evidence.yml` post-release verifier):** Enforces the closed schema requirement of AD-9 (`L322`) and Consistency Conventions (`L1349`: "`hexalith.release-evidence.v4` ... is closed and duplicate-rejecting") using the legacy v3-inherited top-level key set (e.g., `schema_version` vs `schema`, `release_version` vs `version`, `artifacts` vs `packages`, `checks`, `sbom`, `compatibility`, `checksums`, etc.) plus the 5 AD-17 members.
- **Exact Clash / Failure Mode:** Unlike every other schema in the spine (`dependency-graph.v1`, `dependency-release-handoff.v1`, `publication-candidate.v1`, `release-verification-handoff.v3`, `release-verification-handoff-deferred.v1`, `release-ledger-record.v2`, `release-incident-evidence.v1`, `gov1-split-conformance.v1`), AD-17 **never lists the complete closed top-level member set** of `hexalith.release-evidence.v4` (nor the closed sub-schemas of its non-GOV-1 package/symbol/SBOM/checksum/test members). Because offline verification fails closed on any missing or unknown top-level member and `seal.hash` hashes all non-`seal` top-level members, Unit A and Unit B disagree on both schema validity and `seal.hash` for every release.
- **Tightened Rule:** Enumerate the exact closed top-level member set of `hexalith.release-evidence.v4` in AD-17 (using `exactly {...}`), define the closed schema and sort order of every member (packages, symbols, evidence/SBOM/checksums, candidate commit, version, tag, etc.), and pair it with a mandatory shared golden manifest v4 + `seal.hash` fixture across `Hexalith.Builds` publisher actions and FrontComposer `eng/release_evidence.py`.

---

### ADV-03 — `[Critical]` Unspecified `package_set_fingerprint`, Unclosed `FALLBACK_INVALIDATION_FILES` (Omitting `release-publish.yml`), and Split-Codebase `helper_version` in AD-9 Fallback Digest

- **Spine Citations:** AD-9 (`L324-L345`, `L370-L375`), AD-12 (`L505-L509`), AD-19 (`L1256-L1262`), Amendment (`L100-L105`).
- **Unit A (FrontComposer operator CLI / `eng/release_evidence.py fallback-digest` generating `hexalith.attestation-fallback-request.v1`):**
  1. Computes `package_set_fingerprint` as `sha256(AD5_canonical([{"asset_name": f.asset_name, "sha256": f.sha256} for f in package_files]))` (packages only, matching AD-19 attestation subjects).
  2. Includes `.github/workflows/release-publish.yml` and `eng/release_compatibility.py` alongside the 8 files named in AD-12 `L505-L508` in `FALLBACK_INVALIDATION_FILES` (since AD-12 only says those 8 "are members of both", not that the set is closed).
  3. Computes `helper_version` as `sha256(utf8(frontcomposer_release_evidence.__version__))`.
- **Unit B (Candidate-free protected publisher in `Hexalith.Builds` actions verifying `request.fingerprints_sha256`):**
  1. Computes `package_set_fingerprint` as an inline map `{path: sha256}` (or includes `.snupkg` symbol files, or hashes the full `publication-candidate.json` `files` array).
  2. Uses strictly the 8 paths listed in AD-12 `L505-L508` as `FALLBACK_INVALIDATION_FILES` (omitting `.github/workflows/release-publish.yml`).
  3. Because AD-19 (`L1256-L1259`) forbids checking out FrontComposer or importing candidate `eng/release_evidence.py`, computes `helper_version` from its own pinned `Hexalith.Builds` publisher helper's `__version__` string.
- **Exact Clash / Failure Mode:** `fingerprints_sha256` produced by Unit A never matches the digest recomputed by Unit B on any of three independent inputs (`package_set`, `definition` path set, `definition.helper_version`). Every approved fallback request fails closed as `fallback-not-authorized`.
- **Tightened Rule:**
  1. Define `package_set_fingerprint` explicitly in AD-9 as `sha256(AD5_canonical([{"asset_name": f.asset_name, "sha256": f.sha256} for f in sorted_package_rows]))` (exact closed projection, specifying whether `symbol` rows are included or excluded).
  2. Make `FALLBACK_INVALIDATION_FILES` (and `RELEASE_DEFINITION_FILES`) an **explicit closed set** in AD-12 that explicitly includes `.github/workflows/release-publish.yml` (and states whether `eng/release_compatibility.py` is included).
  3. Specify the exact single source of `helper_version` in split-publication mode (either the explicit schema/contract version literal pinned in the active policy / Builds publisher action rather than candidate `eng/release_evidence.py.__version__`, or explicitly read from a closed policy field) and pin a cross-unit fallback-digest golden vector.

---

## High Findings

### ADV-04 — `[High]` AD-13 Static Closure Local-Reference Rule Clashes With AD-12 Same-Repository `release-publish.yml` Pre-Authorization and Non-Builds Reusable Blobs

- **Spine Citations:** AD-12 (`L463-L482`), AD-13 (`L662-L681`).
- **Unit A (`eng/workflow_source_closure.py` obeying AD-13 `L662-L678` to the letter):**
  1. Resolves every local `uses:` reference inside the **same exact repository commit** with only one carve-out for `.hexalith/builds-execution/` (`L664-L665`). When validating an added/changed `release` policy row at the PR gate (`AD-12 L473-L481`), encountering `uses: ./.github/workflows/release-publish.yml` inside `release.yml`: (a) fails closed when `caller` was loaded from `tests/ci-governance/fixtures/` (no commit context to resolve `./.github/workflows/release-publish.yml`), or (b) resolves `./.github/workflows/release-publish.yml` at `candidate` instead of `row.reusable.commit` (failing when `release-publish.yml` changed after `row.reusable.commit`, and yielding `reusable.commit == candidate` instead of the `event_base`-ancestor `row.reusable.commit` mandated by `AD-12 L478-L481`).
  2. Applies the non-Builds `.hexalith/builds-execution/` carve-out only inside a "non-Builds **caller** blob" (`L665`) and permits `ref: ${{ inputs.builds-execution-sha }}` only inside "a Builds blob itself (`domain-ci.yml` or the shared `domain-release.yml`)" (`L673-L678`), rejecting `.hexalith/builds-execution/` or `ref: ${{ inputs.builds-execution-sha }}` inside FrontComposer's `release-publish.yml` (a non-Builds *reusable* blob).
- **Unit B (PR-gate policy validator & `release-publish.yml` author obeying AD-12 `L473-L482` and AD-13 `L673`):** Resolves local `./.github/workflows/release-publish.yml` against `row.reusable.commit` (even when `caller` is a fixture blob) and invokes Builds actions inside `release-publish.yml` via `.hexalith/builds-execution/` with `ref: ${{ inputs.builds-execution-sha }}` (or literal `builds_execution_sha`).
- **Exact Clash / Failure Mode:** Unit A rejects valid pre-authorized `release` policy rows at the PR gate and rejects `release-publish.yml` closures using `.hexalith/builds-execution/`. Additionally, AD-12 never forbids local FrontComposer composite actions (`./.github/actions/...`) in `release.yml`/`release-publish.yml`: if one exists, its `commit` in the policy row (`row.reusable.commit` or `event_base` ancestor) will never equal its runtime wire `commit` (`candidate`), breaking AD-12 `L469` exact `actions` matching.
- **Tightened Rule:** Add explicit rules in AD-13's **Static closure** section:
  1. For a FrontComposer same-repository `release` call (`uses: ./.github/workflows/release-publish.yml`), during policy-row validation resolve the local reusable blob from `row.reusable.commit` (even when `caller` is loaded from `tests/ci-governance/fixtures/`), and at runtime resolve it from `candidate` while checking blob equality against `row.reusable.blob_sha256`.
  2. Explicitly state whether `.hexalith/builds-execution/` is permitted inside FrontComposer's `release-publish.yml` (and if so, require a literal 40-hex `ref:` equal to `builds_execution_sha`, or extend the `inputs.builds-execution-sha` literal caller-binding rule to `release-publish.yml`).
  3. Explicitly forbid local FrontComposer composite actions (`./...` other than `./.github/workflows/release-publish.yml` and the `.hexalith/builds-execution/` carve-out) in `release.yml` and `release-publish.yml`.

---

### ADV-05 — `[High]` Single-Owner Non-Squashed PR Merge Commit (`committer == "web-flow"`) Breaks GitHub Commits API `author/committer == signer` Verification

- **Spine Citations:** AD-15 (`L981-L997`), Deferred — Repository-control hardening (`L1473-L1478`) & Source review and conformance (`L1628-L1639`).
- **Unit A (Single-owner ledger signoff / G-8 conformance verifier):** Queries `main`'s first-parent history (`git log --first-parent`) to find "the commit that first added that file" (AD-15 `L992`) / "the commit introducing that approval" (G-8 `L1633`) — which on a non-squashed merged PR on `main` is the **GitHub merge commit `M`** — and calls GitHub's Commits API to verify `M.verification.verified == true`, `M.author.login == signer`, and `M.committer.login == signer`.
- **Unit B (Single-owner Release Owner merging via GitHub PR UI + verifier checking `pr.head.sha`):** Because a no-bypass `main` ruleset forbids direct pushes and AD-15/G-8 forbid squash and rebase merges (`L982`, `L996`, `L1630`, `L1638`), the sole owner must merge the PR using GitHub's **"Create a merge commit"** operation. GitHub's merge commit `M` on `main` ALWAYS has `M.committer.login == "web-flow"` (never `signer`), whereas the PR's head commit `C_head` (`M^2`, equal to `pr.head.sha`) has `author.login == signer`, `committer.login == signer`, and `verification.verified == true`.
- **Exact Clash / Failure Mode:** Unit A rejects **100% of single-owner ledger signoffs and single-owner G-8 conformance approvals** merged through GitHub's no-bypass PR workflow because `M.committer.login` is `"web-flow"` rather than `signer`. Unit B accepts them by verifying `pr.head.sha` (`M^2`) instead of `M`. (If a PR has multiple commits, Unit A and Unit B also diverge on whether every commit in the PR or only the file-adding commit / `pr.head.sha` must be signed by `signer`.)
- **Tightened Rule:** Specify in AD-15 (`L991-L996`) and G-8 (`L1633-L1639`) that verification identifies the unique non-squashed merged PR via `GET /repos/{owner}/{repo}/commits/{merge_sha}/pulls`, requires `merge_commit_sha` to be a 2-parent merge commit on `main`'s first-parent history with `M^2 == pr.head.sha` (unchanged head), and authenticates `verification.verified == true` and `author.login == committer.login == signer` on **every commit in the PR (`M^1..M^2`, including `pr.head.sha`)** — while requiring `M.verification.verified == true` and `M.committer.login == "web-flow"` (or `signer`) on the merge commit `M` itself.

---

### ADV-06 — `[High]` AD-8 Affected-Module Classifier vs AD-12a Projected Owner (`evidence-only`) Build Trigger & Materialization Clash

- **Spine Citations:** AD-8 (`L297-L312`), AD-12a (`L524`, `L535-L536`, `L567-L568`, `L574-L576`).
- **Unit A (`eng/dependency_graph.py` CI diff & affected-module classifier obeying AD-8 `L297-L308`):** On a PR that moves the depth-1 gitlink `references/Hexalith.Platform` from `old` to `to` under `consumer_projection_transition`, classifies the depth-1 change as `changed` -> affected module is the candidate target `github.com/hexalith/hexalith.platform`. Looks up `github.com/hexalith/hexalith.platform` in `module_build_registry`, where AD-12a (`L535-L536`) mandates its disposition is `evidence-only`. Schedules **zero** affected-module builds (does not schedule `github.com/hexalith/hexalith.frontcomposer`).
- **Unit B (AD-12a affected-build materializer / CI gate obeying AD-12a `L524`, `L567-L568`, `L574-L576`):** Expects a depth-1 change to a projected owner (`Hexalith.Platform`) to trigger an isolated build of its `consumer_repository` (`github.com/hexalith/hexalith.frontcomposer`) with the two sealed `source_files` Compile blobs materialized into the isolated FrontComposer checkout (and fails or produces a different `affected_modules` / build-proof set than Unit A).
- **Exact Clash / Failure Mode:** AD-8 contains no rule routing a changed `consumer_source_projections` owner (whose own disposition is forced to `evidence-only`) to build its `consumer_repository`, nor does AD-8 `L309-L312` specify when the isolated FrontComposer build materializes the two AD-12a Compile blobs (always when FrontComposer is built vs only when the projected owner changed). Unit A builds nothing on a Platform transition commit while Unit B builds FrontComposer (or Unit A builds FrontComposer without materializing the two Compile blobs and fails MSBuild compilation).
- **Tightened Rule:** Amend AD-8 and AD-12a explicitly:
  1. State whether a depth-1 `added`/`changed`/`removed` edge for an active `consumer_source_projections` owner adds its `consumer_repository` (`github.com/hexalith/hexalith.frontcomposer`) to the affected-build set in addition to recording the owner as `evidence-only`.
  2. State in AD-8 `L309-L312` that whenever `consumer_repository` is materialized for an isolated affected build and an active AD-12a projection is selected at the candidate root, the materializer extracts the exact two sealed `source_files` blobs into the projection's `source_root_property` paths (and never the umbrella tree).

---

### ADV-07 — `[High]` AD-12a Unspecified `inventory_sha256` Digest Input, `source_files`/`compile_links` Types, and `transition.profiles` Merge Semantics

- **Spine Citations:** AD-12a (`L530-L548`, `L560-L574`).
- **Unit A (Python collector `eng/dependency_graph.py` & policy author):**
  1. Computes `inventory_sha256` as AD-5 canonical SHA-256 of the sorted array of full AD-4 depth-2 edge objects (`[{owner_repository, owner_commit, path, repository, commit, depth, ...}]`).
  2. Represents `source_files` as a JSON object `{relative_path: sha256}` (entering `hexalith.consumer-source-projection.v1.projection_digest`), `compile_links` as `{relative_path: msbuild_link}`, and `root_selectors_sha256` over a sorted array `[{path, repository, commit}]`.
  3. Treats non-empty `consumer_projection_transition.profiles` as a key-by-key **overlay** over base `policy.profiles` (replacing only listed profile names).
- **Unit B (C# Governance consumer / independent verifier):**
  1. Computes `inventory_sha256` as AD-5 canonical SHA-256 of `[{path, repository, commit}]` (omitting `owner_repository`/`owner_commit`/`depth`, analogous to `root_selectors_sha256` on `L562-L564`) or raw `.gitmodules` + `ls-tree` map `{path: {repository, commit}}`.
  2. Expects `source_files` as a sorted array `[{path, sha256}]` and `compile_links` as a sorted string array, or `root_selectors_sha256` over a `{path: {repository, commit}}` map.
  3. Treats non-empty `consumer_projection_transition.profiles` as a **full replacement** map requiring every referenced profile name.
- **Exact Clash / Failure Mode:** Unit A and Unit B compute incompatible `inventory_sha256`, `root_selectors_sha256`, and `projection_digest` hashes, reject each other's policy rows and `hexalith.consumer-source-projection.v1` reports, and disagree on whether an unlisted semantic profile (e.g., `commons` when only `root` changed) remains valid during a `consumer_projection_transition`.
- **Tightened Rule:** Pin in AD-12a: (1) the exact AD-5 canonical projection and sort key for `inventory_sha256`, `root_selectors_sha256`, and `consumer_configuration_sha256`; (2) the exact JSON types and member shapes of `source_files` and `compile_links` in both policy and `hexalith.consumer-source-projection.v1`; and (3) that `consumer_projection_transition.profiles` is a strict key-by-key overlay of complete closed profile objects over existing keys in top-level `profiles` (unknown keys fail closed; omitted existing keys retain their base definitions).

---

### ADV-08 — `[High]` AD-16 `builds_execution_sha` Lineage Admission Lacks Closed Action-Path Predicate & Git-Ancestry vs Policy-History Semantics

- **Spine Citations:** Amendment (`L110-L115`), AD-16 (`L1053-L1059`), Deferred G-8 (`L1579-L1580`).
- **Unit A (`eng/release_contract.py` lineage checker):** Interprets AD-16 `L1054-L1057` as FrontComposer first-parent active-base policy history only: walks `main`'s first-parent commits back to the commit containing anchor `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a`, and admits any Builds commit `S` that appeared as `action.commit` on every `github.com/hexalith/hexalith.builds` action (e.g., `Github/initialize-build/action.yml` or `Github/publish-domain-release/action.yml`) of any FrontComposer same-repository `release` row in a policy commit that became an active base — without requiring `S` to be a Git descendant of `a8a50859...` inside `Hexalith.Builds`.
- **Unit B (`eng/validate_gov1_conformance.py` / C# Governance lineage checker):** Reads "requires the exact owner-accepted Builds implementation-action coordinates in the Release closure. A catalog gitlink, historical publisher pin or unrelated action cannot admit this revision" (`L1056-L1057`) as requiring a specific allowlist of Builds `action.path` coordinates (e.g., requiring `Github/publish-domain-release/action.yml` and rejecting `Github/initialize-build/action.yml` as an unrelated action), AND/OR requires `S` to be a Git descendant of `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a` inside `Hexalith.Builds`.
- **Exact Clash / Failure Mode:** Neither AD-16 nor G-8 enumerates which Builds `action.path` values qualify as "implementation-action coordinates" vs "unrelated action", nor states whether Git ancestry inside `Hexalith.Builds` is part of the lineage predicate. A Builds commit introduced via a different Builds action path or on a divergent `Hexalith.Builds` branch is admitted by Unit A and rejected by Unit B (or vice versa, a non-publishing helper action mistakenly admits a Builds SHA in Unit A while Unit B rejects it).
- **Tightened Rule:** Define the AD-16 admission predicate mechanically:
  1. Name the exact required Builds implementation-action `path` set (or policy-declared closed list) that admits a FrontComposer Release `builds_execution_sha` (distinct from unrelated Builds actions).
  2. Explicitly state whether lineage admission is (a) strictly FrontComposer first-parent active-base policy-history membership (from an anchor-bearing `main` commit forward) OR (b) additionally requires Git commit ancestry in `Hexalith.Builds` from `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a`.

---

### ADV-09 — `[High]` AD-19 `concurrency: governed-release-nuget-<version>` Clashes With Single-Job No-Candidate-Input Boundary in `release-publish.yml`

- **Spine Citations:** Amendment (`L100-L105`, `L115-L116`), AD-15 (`L815-L818`), AD-18 (`L1101-L1108`), AD-19 (`L1216-L1218`, `L1252-L1255`, `L1301-L1302`).
- **Unit A (`release.yml` + `release-publish.yml` author):** Obeys AD-15 `L816` (exactly one job in `release-publish.yml`) and AD-19 `L1301-L1302` (`concurrency: governed-release-nuget-<version>` with `cancel-in-progress: false`). Because GitHub Actions evaluates `concurrency.group` **before the job starts on a runner** (before any step can download or authenticate `publication-candidate-<id>-<att>`), Unit A must either (i) pass `version` as a `workflow_call` input from `release.yml` into `release-publish.yml` (`group: governed-release-nuget-${{ inputs.version }}`) and cross-check `inputs.version == descriptor.release_plan.version` after archive authentication, or (ii) add a second job inside `release-publish.yml` to authenticate the archive first and pass `version` to the publishing job.
- **Unit B (Governance static assertions / `release-evidence.yml` job-topology classifier):**
  - If Unit A uses option (i) (`inputs.version`), Unit B obeying Amendment `L103-L104` ("All candidate data comes from authenticated artifacts and read-only Git objects") and `L115-L116` rejects a candidate-derived `version` `workflow_call` input on `release-publish.yml` (and AD-19 never specifies a validation check between `inputs.version` and `descriptor.release_plan.version`).
  - If Unit A uses option (ii) (two jobs in `release-publish.yml`), Unit B obeying AD-15 `L815-L818` ("Authenticate exactly one builder in `release.yml` and one publisher in the called `release-publish.yml`") classifies the run as `missing-artifact` (unexpected/duplicate job topology).
- **Exact Clash / Failure Mode:** In GitHub Actions, a single-job reusable workflow cannot bind `concurrency.group` to a value read inside that job from a downloaded ZIP artifact. The spine simultaneously requires `concurrency: governed-release-nuget-<version>` ("with the already validated canonical version bytes"), single-job topology in `release-publish.yml`, and no untrusted candidate inputs — making any conforming implementation fail Unit B's checks.
- **Tightened Rule:** Explicitly define the closed `workflow_call` input contract of `release-publish.yml` in AD-19: permit a single scheduling-only `version` input validated by `release.yml` before calling `release-publish.yml` solely to bind `concurrency.group: governed-release-nuget-${{ inputs.version }}` (`cancel-in-progress: false`), AND mandate that pinned publisher code inside `publish-publication-candidate` fails closed (`classification-blocked` / `non-compliant`) before `NuGet/login` if `inputs.version` does not byte-equal the authenticated `descriptor.release_plan.version` (or alternatively allow a single constant `concurrency.group: governed-release-nuget-production` lock without passing candidate `version`).

---

### ADV-10 — `[High]` AD-15 `release_run.job_results` YAML Job IDs vs GitHub Actions Jobs API Display Names (`release / build-publication-candidate`) & Shape (iii) Lookup

- **Spine Citations:** AD-15 (`L722-L729`, `L765-L770`, `L815-L828`), AD-18 (`L1155-L1160`).
- **Unit A (`.github/workflows/release.yml` author):** Preserves the exact Jobs API display names mandated by AD-15 `L817-L818` (`release / build-publication-candidate` and `release / publish-publication-candidate`). Because GitHub Actions YAML job IDs (`[A-Za-z_][A-Za-z0-9_-]*`) **cannot** contain spaces or `/`, Unit A gives the builder YAML job ID `build` with `name: release / build-publication-candidate`, the auth job ID `prepare` with `name: Authenticate Release`, and the reusable-call job ID `publish` with `name: release` (`uses: ./.github/workflows/release-publish.yml`, which causes GitHub Actions to name the callee job `release / publish-publication-candidate`). Per AD-15 `L766-L768`, the handoff emitter writes `release_run.job_results: {"prepare": "success", "build": "success", "publish": "skipped"}`.
- **Unit B (`release-evidence.yml` verifier & classifier):** Obeys AD-15 `L726-L729` (authenticating `job_results` directly against the GitHub Actions Jobs API, even for off-`main` deferred dispatches where reading the branch workflow blob is forbidden!) and AD-15 `L820-L825` (Shape (iii): looking up `"release"` in `release_run.job_results` as the publisher caller job). Because GitHub's `GET /actions/runs/<id>/attempts/<attempt>/jobs` returns ONLY display `name` strings (never YAML job IDs), Unit B cannot match `"build"` against `"release / build-publication-candidate"` or `"prepare"` against `"Authenticate Release"`, and fails to find key `"release"` in `job_results` under Shape (iii).
- **Exact Clash / Failure Mode:** Every valid `release.yml` whose YAML job IDs differ from Unit B's assumed keys — and every off-`main` deferred sentinel where the verifier cannot parse the workflow blob to learn the ID-to-`name` mapping — fails closed as `missing-artifact`.
- **Tightened Rule:**
  1. Pin the exact closed YAML job IDs and display `name`s of `release.yml` in AD-15 (explicitly requiring caller job ID `release` for the reusable workflow call and fixing the exact builder/auth job IDs, or defining the explicit `job_id -> api_job_name` mapping in the authorized topology).
  2. For off-`main` deferred dispatches (`L727-L729`), clarify that Jobs API authentication verifies that zero publication-capable jobs ran and that the aggregate 3-state `conclusion` agrees with the completed Jobs API entries rather than requiring 1:1 string equality between YAML `job_results` keys and Jobs API display `name`s.

---

## Medium Findings

### ADV-11 — `[Medium]` Unspecified Sort-Key Tuples for Object Arrays (`AD-18 required_reviewers`, `AD-9 approval.approvers`, and `AD-19 subject-checksums` / `statement.subject`)

- **Spine Citations:** AD-9 (`L357-L359`, `L364-L372`), AD-15 (`L946`, `L954`), AD-18 (`L1127-L1129`), AD-19 (`L1263-L1264`, `L1278-L1279`).
- **Unit A (Producer):**
  1. Sorts `environment_protection.required_reviewers` (`{type, id, login, slug}` with nullable `login`/`slug`) by `(type, id)`.
  2. Sorts `approval.approvers` (`{login, user_id}` in `attestation-fallback-authorization.v3`) by `(login, user_id)`.
  3. Writes `subject-checksums` lines `<sha256>  <asset_name>` sorted ordinally by `asset_name` (yielding `statement.subject` in `name` order).
- **Unit B (Verifier / Second Producer):**
  1. Sorts `required_reviewers` by `(type, login or "", slug or "", id)` or `(id, type)`.
  2. Sorts `approval.approvers` by `(user_id, login)` or `(login.lower(), user_id)`.
  3. Sorts `subject-checksums` lines ordinally as raw strings (which sorts by leading `<sha256>` first!) or checks exact array equality on `statement.subject` using `(digest.sha256, name)` order.
- **Exact Clash / Failure Mode:** Dictionaries with nullable fields have no language-native total order (Python raises `TypeError` on direct dict or `None`/`str` comparison). Whenever >= 2 reviewers, >= 2 fallback approvers, or >= 2 `.nupkg` packages exist, Unit A and Unit B produce different AD-5 canonical bytes and fail `ledger_record_sha256` / duplicate-observation byte-identity (AD-15 `L946`), `attestation.fallback.sha256` (AD-9 `L371`), or attestation subject verification (AD-19 `L1278-L1279`).
- **Tightened Rule:** State the exact ordinal sort-key tuple for each surface:
  1. `required_reviewers`: `(type, id)` (with `id` numeric ascending; `login`/`slug` unique per `(type, id)`).
  2. `approval.approvers`: `(login.lower(), login, user_id)` (or `(user_id, login)`).
  3. `subject-checksums` and `statement.subject`: sorted ordinally by `asset_name` (`subject.name`), with verifier also rejecting duplicate names and comparing against the `name`-sorted expected package set.

---

### ADV-12 — `[Medium]` Unspecified `incident.phase` Mapping and Unpublished `release.{version, tag}` / `ledger.tag` Nullability Break Byte-Identical Ledger Determinism

- **Spine Citations:** AD-15 (`L785-L789`, `L809`, `L866-L879`, `L940-L946`).
- **Unit A (`release.yml` + `release-evidence.yml` implementation #1):**
  1. Emits `incident: {kind: "deferred-no-ci-handoff", phase: "ci-authentication"}`, `{kind: "partial-publish-incident", phase: "publisher"}` (when `publication_started=true` with zero external bytes), `{kind: "missing-artifact", phase: "builder"}` (when `publication-candidate` is missing), and `{kind: "non-compliant", phase: "post-release"}` (when `actors.environment` is `null`).
  2. For `gate-frozen` with a non-null `descriptor.release_plan`, populates `handoff.release.version = release_plan.version`, `handoff.release.tag = release_plan.tag`, and `ledger.tag = release_plan.tag`, and encodes `github_release_id` as a positive safe integer when published.
- **Unit B (`release.yml` + `release-evidence.yml` implementation #2 / ledger auditor):**
  1. Emits `incident: {kind: "deferred-no-ci-handoff", phase: "handoff"}`, `{kind: "partial-publish-incident", phase: "github-release"}`, `{kind: "missing-artifact", phase: "handoff"}`, and `{kind: "non-compliant", phase: "publisher"}`.
  2. Sets `handoff.release.{version, tag}` and `ledger.tag` to `null` whenever `published == false` (treating them as published-release attributes rather than planned-release attributes), or encodes `github_release_id` as a string.
- **Exact Clash / Failure Mode:** AD-15 `L946` mandates that duplicate ledger observations for the same `(release_run, verification_run)` key must be **byte-identical**, and AD-15 `L954` seals canonical ledger bytes into `ledger_record_sha256`. Unit A and Unit B produce non-identical handoffs and ledger records for identical Release attempts and reject each other's outputs.
- **Tightened Rule:** Add a closed deterministic table in AD-15 mapping every incident condition (with tie-breaking precedence when multiple phases fail, e.g., both GitHub Release and NuGet fail) to one exact `incident.phase` value; explicitly specify whether `handoff.release.{version, tag}` and `ledger.tag` are populated from `descriptor.release_plan` whenever available or strictly `null` when `publication_started == false`; and specify `github_release_id` as a positive safe integer or `null`.

---

### ADV-13 — `[Medium]` Policy-Selection Ambiguity for `post_release` Evaluator Authorization (`head_sha^1` vs `ci_handoff.dependency_policy.commit` / `packet.policy_commit`)

- **Spine Citations:** AD-12 (`L424-L431`), AD-15 (`L850-L852`, `L866-L878`), Structural Seed (`L1425`), Deferred G-8 (`L1488-L1493`, `L1581-L1590`).
- **Unit A (`release-evidence.yml` obeying AD-12 `L424-L428`):** Authenticates its own `post_release` evaluator closure against `verification_run.head_sha^1` (the first parent of the `main` commit running `release-evidence.yml`), which differs from `ci_handoff.dependency_policy.commit` whenever (a) `release-evidence.yml` runs post-advancement via `.github/release-evidence-recovery.json` (`L1425`) or after another commit merged to `main`, or (b) `frontcomposer_commit` landed via a multi-commit push where `revisions.base != head_sha^1`.
- **Unit B (`eng/validate_gov1_conformance.py` / independent ledger auditor obeying AD-15 `L850-L852` and G-8 `L1587-L1589`):** Reads AD-15 `L850-L852` ("It reloads the exact base/before policy ... authenticates its own AD-12 `post_release` closure") and G-8 `L1587-L1589` ("the ledger's verifier `evaluator` authenticates independently against `evaluator_authorizations.post_release`") as authenticating `ledger.evaluator` against `ci_handoff.dependency_policy.commit` / `packet.policy_commit`.
- **Exact Clash / Failure Mode:** When `verification_run.head_sha^1 != ci_handoff.dependency_policy.commit` (e.g., post-advancement recovery verification after a `post_release` workflow update, or multi-commit push), Unit A accepts its `post_release` closure while Unit B rejects `ledger.evaluator` as unauthorized (and `release-ledger-record.v2` does not record the policy commit that authorized `ledger.evaluator`).
- **Tightened Rule:** Reword AD-15 `L850-L852` and G-8 `L1587-L1589` to state explicitly that `ledger.evaluator` is ALWAYS authenticated against `evaluator_authorizations.post_release` in the policy at `ledger.evaluator.caller.commit^1` (`verification.run.head_sha^1`), independent of `ci_handoff.dependency_policy.commit` / `packet.policy_commit` (which governs only the Release attempt's CI/Release closures, dependency graph, fallback, and Release Owner approvals). Also clarify how `.github/release-evidence-recovery.json` push runs avoid 2-commit push self-authorization (by requiring `github.event.before` when `event == "push"` or enforcing single-merge-commit PRs on `main`).

---

### ADV-14 — `[Medium]` G-8 Conformance Packet Unspecified Run-Projection Expectations (`event`, `workflow_path`, `job_name`), `hostile_candidate` Commit Model, and Base64url Header Padding

- **Spine Citations:** Deferred — Source review and conformance (`L1502-L1536`, `L1549-L1560`, `L1594-L1597`), AD-8 (`L283-L284`), AD-9 (`L337`).
- **Unit A (Conformance packet & review-report producer):**
  1. Runs `evidence_runs.hostile_candidate` on a `pull_request` (recording `event: "pull_request"` and `head_sha = github.sha`, the 2-parent synthetic PR merge commit per AD-8 `L283-L284`, or recording `event: "push"` on a test branch), sets `gate_frozen_release.run.job_name` to the handoff-emitter job name (or `"release / build-publication-candidate"`), and sets `reviewer_reports[*].producer` to a `workflow_dispatch` workflow.
  2. Encodes `<!-- bmad-review:<base64url-AD-5-canonical-header> -->` (`L1525`) using standard RFC 4648 padded base64url (`base64.urlsafe_b64encode` retaining `=` padding).
- **Unit B (`eng/validate_gov1_conformance.py`):**
  1. Enforces "a closed GitHub event string expected by the validator" (`L1504`) expecting `workflow_dispatch` for `hostile_candidate` (or `pull_request` with `workflow_run.head_sha`, the 1-parent PR branch tip required by `L1594-L1595`: "a commit whose sole parent is `base_commit == frontcomposer_commit`"), expects a different `job_name` for `gate_frozen_release.run`, and rejects Unit A's `event`/`workflow_path`/`job_name` for `checks[*].producer` and `reviewer_reports[*].producer`.
  2. Mirrors AD-9 `L337` ("unpadded RFC 4648 base64url") and strips `=` padding before byte-comparing the Markdown report's first line (`L1525`), rejecting 2/3 of Unit A's review reports.
- **Exact Clash / Failure Mode:** Two conforming implementations of the G-8 packet generator and validator reject each other on `event`/`job_name`/`workflow_path` validation, on `hostile_candidate` commit parentage, and on `=` padding in the review header line.
- **Tightened Rule:** In G-8 (`L1502-L1597`):
  1. Specify the exact allowed `(workflow_path, job_name, event)` tuples for `ci.run`, `gate_frozen_release.run`, `verification.run`, `hostile_candidate.run`, `checks[*].producer`, and `reviewer_reports[*].producer`.
  2. Specify that `hostile_candidate.run.head_sha` is the GitHub Actions API `workflow_run.head_sha` (the 1-parent branch commit whose sole parent is `frontcomposer_commit`, NOT a 2-parent PR merge commit).
  3. Explicitly specify **unpadded** RFC 4648 base64url (matching AD-9 `L337`) for `<!-- bmad-review:<base64url-AD-5-canonical-header> -->` on `L1525`.

---

### ADV-15 — `[Medium]` GitHub Login Case-Matching & Case-Collision Ambiguity in `release_owner_logins`

- **Spine Citations:** AD-9 (`L358-L359`), AD-15 (`L958`, `L965`, `L998-L1003`), AD-18 (`L1152-L1153`, `L1167-L1173`, `L1179`), Executable Policy Authority (`L1357`), Deferred G-8 (`L1606`, `L1617`, `L1633`).
- **Unit A (Policy parser & verifier #1):** Normalizes `release_owner_logins` to ASCII-lowercase (or checks ASCII case-insensitive uniqueness so `["Alice", "alice"]` is rejected as a duplicate rather than counting as `len == 2`), and matches GitHub API `user.login` case-insensitively against `release_owner_logins` while preserving original API spelling in evidence bodies (per AD-15 `L999`).
- **Unit B (Policy parser & verifier #2):** Validates `release_owner_logins` using byte-exact ordinal uniqueness/sorting (`L1357`: "ordinally sorted, unique nonempty GitHub logins") and checks `api_login in release_owner_logins` case-sensitively.
- **Exact Clash / Failure Mode:**
  1. If policy records `["jfrancois"]` while GitHub API returns `"JFrancois"` (as AD-15 `L999` explicitly anticipates: "its original API spelling appears in the body"), Unit B classifies a legitimate Release Owner's approval as `review_state: "missing-approval"` (AD-18 `L1170-L1173`) and rejects valid AD-9 fallback approvals and AD-15/G-8 signoffs.
  2. Conversely, if policy contains case-colliding spellings `["Alice", "alice"]` of one GitHub account, Unit B accepts it as `len(release_owner_logins) == 2` (switching into multi-owner mode while only one human exists), whereas Unit A rejects the policy as malformed.
  3. Mixed-case logins also sort differently under ordinal ASCII (`"Bob" < "alice"`) vs lowercase (`"alice" < "bob"`).
- **Tightened Rule:** Require `release_owner_logins` in `eng/dependency-graph-policy.json` to be strictly **ASCII-lowercase**, ordinally sorted, and unique (failing closed on uppercase or case-colliding entries), and mandate that all membership checks against `release_owner_logins` (AD-9, AD-15, AD-18, G-8) compare `api_login.lower()` while preserving original API spelling in evidence bodies (and sorting `actors.environment.approvers` by `(login.lower(), login)` or explicitly specifying ASCII-ordinal on API spelling).

---

## Low Findings

### ADV-16 — `[Low]` AD-7 Archive `path depth` Definition (Segments vs Slashes) and AD-18 Custom `deployment-branch-policies` Tag-Policy Handling

- **Spine Citations:** AD-7 (`L262`), AD-18 (`L1130-L1135`, `L1179-L1181`), Consistency Conventions (`L1344`).
- **Unit A (Builder / Environment Sampler #1):**
  1. Interprets AD-7 `path depth` ceiling `8` (`L262`) as directory nesting depth (`path.count("/") <= 8`, allowing 9 segments `d1/d2/d3/d4/d5/d6/d7/d8/file.nupkg`, with root files at depth 0).
  2. Collects `branches` from `GET /environments/production/deployment-branch-policies` (`L1134-L1135`) as `[p["name"] for p in branch_policies]` regardless of `p["type"]` (`"branch"` vs `"tag"`).
- **Unit B (Publisher ZIP Scanner / Environment Sampler #2):**
  1. Interprets AD-7 `path depth` ceiling `8` as path segment count (`len(path.split("/")) <= 8`, max 7 slashes, with root files at depth 1).
  2. Filters `deployment-branch-policies` to `p["type"] == "branch"` and fails closed (non-compliant) if any `p["type"] == "tag"` policy exists on `production`.
- **Exact Clash / Failure Mode:** Unit B rejects an 8-slash (9-segment) archive member accepted by Unit A; and if a `production` environment has a `type: "tag"` policy named `"main"` (or `"v*"`), Unit A and Unit B produce different `environment_protection.deployment_branch_policy.branches` arrays and opposite compliance verdicts.
- **Tightened Rule:**
  1. Define AD-7 archive `path depth` explicitly as the number of `/`-separated path segments (`len(path.split("/"))`, so a root member like `publication-candidate.json` has depth `1` and at most `8` segments / `7` `/` separators are allowed).
  2. Clarify in AD-18 `L1134-L1135` & `L1181` that `deployment-branch-policies` compliance requires zero `type == "tag"` policies and `branch` policies equal to `["main"]` (and specify how any observed `type == "tag"` policy is represented in `deployment_branch_policy` or fails compliance).
