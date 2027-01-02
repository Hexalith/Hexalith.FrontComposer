# Architecture Spine Finalize Gate Review — Rubric Walker (Post-Validate Update)

- **Lens:** Rubric Walker (Good-Spine Checklist + 2026-11-29 Validation Closure Audit)
- **Date:** 2026-11-29
- **Target:** [`ARCHITECTURE-SPINE.md`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md) (1,964 lines; LF SHA-256 `f5d09bb19fd0a0f20d12c08b5fc88d5fa352f672c6e35a802d7b75c7ade71eb2`, raw CRLF SHA-256 `e23108ea8786f049b5b3b8943aaa3a4609ec744679b8be9aace0969675d17339`; `lint_spine.py`: 0 findings, 20 AD IDs valid)
- **Companions & sources checked:** `SPEC.md`, `owner-decisions.md`, `planning-artifacts/architecture.md`, `project-docs/architecture.md`, `FC-DEP-1`, `nonconformance-register-2026-09-08.md`, `spec-17-1` L576–584 digest table, `prd.md`, `prd-addendum-2026-09-08.md`, `g2-hexalith-builds-inline-pre-publish-gate-request.md`, `gov-1`, `epics.md`, `spec-g8-split-publisher-credential-contract.md`, `epic-17-context.md`, and brownfield `eng/` baseline at HEAD `3534155e6721b5f8b8ae2f8f7527eddba150ca6b`.
- **Verdict:** **PASS WITH MINOR REVISIONS** — **0 Critical, 0 High, 2 Medium, 1 Low**. All 37 findings from [`validation-report-2026-11-29.md`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/validation-report-2026-11-29.md) (`C-1`–`C-4`, `H-1`–`H-14`, `M-1`–`M-14`, `L-1`–`L-5`) closed cleanly in substance across the spine and primary companions, all 6 AD-5 / AD-13 cryptographic golden vectors reproduced bit-for-bit, all 9 `spec-17-1` L576–584 LF SHA-256 and Git blob digests matched the working tree 100%, and all local links/anchors resolved. Three minor post-edit cleanups remain (two Medium, one Low) before closing Finalize.

---

## Good-Spine Checklist Scorecard

| # | Dimension | Status | Evidence Summary |
|---|---|---|---|
| 1 | Fixes all real divergence points for the level below (epic → stories) and misses none | **Pass** | All epic-level seams from the 2026-11-29 validation closed cleanly: `release.yml` unprotected pre-call policy gate (`C-2`), same-repo PR-gate closure recomputation (`H-3`), publisher-owned run-bound artifacts across `workflow_call` failure (`C-1`), closed 17-member `hexalith.release-evidence.v4` (`C-3`), closed fallback digest/definition lists (`C-4`), pinned YAML job IDs/display names (`H-12`), AD-8/AD-12a projected-owner build routing & canonical digests (`H-10`), AD-16 3-part mechanical admission (`H-11`), and `incident_recovery` trigger/inputs/fallback (`M-1`). One minor precision cleanup remains on `release_run` shape and AD-19 upload sequencing for the two new `C-1` artifacts (`RW-PV-01`). |
| 2 | Every `AD` Rule is enforceable and prevents its stated `Prevents` divergence | **Pass** | All 20 ADs (`AD-1`–`AD-19` + `AD-12a`) are machine-enforceable, fail-closed, and free of circularity: `can_admins_bypass` moved to `GET /environments/production` (`H-1`), Fulcio X.509 extensions separated from `runDetails.builder.id` with TUF/Rekor/RFC 3161 (`H-2`), `production` branch policy hardened (`H-4`), pre-publication enforcement of `environment_protection`/`/approvals`/`run_attempt == 1`/multi-owner `approver != actor` (`H-5`), constant concurrency + zero candidate `workflow_call` inputs + inner `.nupkg`/`.nuspec` scanning (`H-6`), YAML 1.2 AST parsing + no `.hexalith/builds-execution/` in protected/post-release/recovery (`H-7`), merge-commits-only `main` (`H-8`), and `web-flow` 2-parent merge commit verification (`H-9`). All 6 AD-5 / AD-13 golden vectors reproduced exact. |
| 3 | Nothing under `Deferred` can let two units diverge | **Pass** | Deferred boundaries (depth > 2, Git SHA-256 OIDs, mandatory BUILD-CAT-1 marker, general runtime closure recomputation, network byte ceilings, automatic incident issues) remain cleanly fenced behind schema versions or availability budgets. G-8 conformance packet schema, allowed `(workflow_path, job_name, event)` tuples, 1-parent `hostile_candidate`, unpadded base64url header, and owner-count PR protocol (`M-8`, `H-9`) are fully closed. |
| 4 | Named tech is verified-current and consistently pinned across the spine | **Pass** | `Stack` (L1655–1665) refreshed to 2026-11-29 (`Git 2.53.0`/upstream `2.56.1`, `Python 3.12.3` on `ubuntu-24.04` & `3.14.4` local / 3.12+ stdlib rule, `.NET SDK 11.0.100`, `actions/upload-artifact` v7.0.1 / `v7.0.2`, `actions/attest` v4.2.0 / `v4.2.2`, `NuGet/login` v1.2.0 pinned at `8d196754…`), and `NUGET_USER`/`nuget_user` governed in AD-18, `Executable Policy Authority`, and `Named identifier` (`M-3`, `M-4`). |
| 5 | Ratifies rather than contradicts the brownfield codebase | **Pass** | `eng/publication_candidate.py` & `tests/eng/test_publication_candidate.py` added to `Structural Seed`, Mermaid graph, and `Capability → Architecture Map`; AD-17 v4 matches `eng/release_evidence.py` v3 baseline (`packages[*]` 10 fields, `package_set_fingerprint` from `eng/release-package-inventory.json`, `helper_version` record); AD-12a canonical digests and `consumer_projection_transition` ratify `eng/dependency_graph.py`; remaining brownfield deltas (`NC-37` 3-tuple diff key, `NC-38` `FALLBACK_INVALIDATION_FILES`, `NC-39` `ubuntu-latest`) tracked in `nonconformance-register-2026-09-08.md` (`M-13`). |
| 6 | Covers driving spec / PRD / parent capabilities without silent drops | **Pass** | `SPEC.md` (LF SHA-256 match `f5d09bb1…`), `prd.md`, `prd-addendum-2026-09-08.md`, `planning-artifacts/architecture.md`, `project-docs/architecture.md`, `FC-DEP-1`, `g2-request`, `gov-1`, `epics.md`, `spec-g8-split-publisher-credential-contract.md`, `epic-17-context.md`, and all 9 `spec-17-1` L576–584 digests align cleanly on `v6.0.1`–`v6.3.0` (`H-13`), same-repo OIDC (`H-14`), runtime-arch fixes (`M-14`, `L-5`), and `R39`–`R44`. Only `owner-decisions.md` lagged the final spine hash and `M-2`/`H-4`/`H-8` ruleset wording (`RW-PV-02`), and legacy register rows `NC-13`/`NC-21`/`NC-22` warrant a supersession note (`RW-PV-03`). |
| 7 | No new/amended `AD` weakens or contradicts an Inherited Invariant | **Pass** | All seven Inherited Invariants hold across `AD-1`–`AD-19` and `AD-12a`; `L-1` removes legacy `issues: write` / `pull-requests: write` scopes from AD-18. |
| 8 | Operational & environmental envelope decided, deferred, or logged | **Pass** | `production` environment, `ubuntu-24.04` runners, GitHub.com-only scope, `main` ruleset (`len == 1` vs `len >= 2`), `release-incident-preservation.yml` trigger/inputs/fallback (`M-1`), `.github/release-evidence-recovery.json` `hexalith.release-evidence-recovery.v1` (`L-2`), and NuGet.org Trusted Publishing policy revocation (`M-4`) are all explicitly specified. |
| 9 | Spine discipline, internal consistency & verification hygiene | **Pass** | `lint_spine.py` passes with 0 findings; AD-18 carries `[ADOPTED]` (`L-2`); McpCli banner trimmed and `companions:` expanded (`L-4`); Deferred links point to 2026-11-29 receipts (`M-14`); all local links/anchors resolve (`ARCHITECTURE-SPINE.md` 11/11, `planning-artifacts/architecture.md` 32/32, `project-docs/architecture.md` 33/33, `SPEC.md` 1/1, `owner-decisions.md` 3/3). |

---

## Validation-Report 2026-11-29 Closure Audit (37/37 Findings)

| Finding(s) | Status | Verified Location(s) |
|---|---|---|
| **C-1** | **Closed** *(minor follow-up `RW-PV-01`)* | Spine L109–111, AD-15 L819–839, L892, L902–906, L940–941, L993–994, L1102–1103, L1202–1203, AD-19 L1575–1585, L1633–1634 |
| **C-2** | **Closed** | Spine L101–104, L117–118, AD-12 L535–544, L572–578, AD-13 L782–783, Deferred L1778, L1785–1786, L1882 |
| **C-3** | **Closed** | AD-17 L1272–1299 (exact 17 top-level members, `packages[*]` 10 members, `seal` over 16 others, golden fixture; matches `eng/release_evidence.py`) |
| **C-4** | **Closed** | AD-9 L356–372 (`package_set_fingerprint`, split `helper_version`, golden vector), AD-12 L570–580 (closed 19/21-file sets) |
| **H-1** | **Closed** | AD-9 L386–397 (`GET /environments/production` owns `can_admins_bypass == false`; `/approvals` matched on `{id, name}`) |
| **H-2** | **Closed** | Spine L130–135, AD-19 L1530–1571 (TUF root, Rekor/RFC 3161, Fulcio X.509 extensions, separate `runDetails.builder.id`, `workflow_dispatch` inputs, committed golden bundle) |
| **H-3** | **Closed** | AD-13 L753–766 (PR-gate resolves `.github/workflows/release-publish.yml` from `row.reusable.commit` even for fixture callers; local composite actions & `.hexalith/builds-execution/` forbidden in `release-publish.yml`) |
| **H-4** | **Closed** *(companion note `RW-PV-02`)* | AD-18 L1336–1337, L1378–1381, L1430–1433, Deferred L1759–1760, L1898–1899, `SPEC.md` L61 & L91, `architecture.md` L400–401 |
| **H-5** | **Closed** | Spine L136–141, AD-9 L389, L400–401, AD-18 L1332–1342, L1366–1367, L1384–1388, L1413–1424, L1428–1435 |
| **H-6** | **Closed** | Spine L107–108, L112–113, L140, AD-15 L809–810, AD-19 L1504–1516, L1579–1581, L1641 (`release_package_ids`) |
| **H-7** | **Closed** *(register note `RW-PV-03`)* | AD-13 L747–752, L763–774 (strict YAML 1.2 AST, no `container:`/`services:`/custom `defaults.run.shell`, no `.hexalith/builds-execution/` in protected/post-release/recovery) |
| **H-8** | **Closed** *(companion note `RW-PV-02`)* | AD-12 L478–479, AD-15 L1152–1153, AD-16 L1240–1241, Deferred L1762–1763, L1943, `SPEC.md` L61 & L91, `architecture.md` L398–399 |
| **H-9** | **Closed** | AD-15 L1160–1169, Deferred L1939–1946 (`GET /commits/<M>/pulls`, `M^2 == pr.head.sha`, `M` allows `web-flow`, all `M^1..M^2` require signer-owned verified signature excluding `web-flow`) |
| **H-10** | **Closed** | AD-8 L327–329, L338–341, AD-12a L606–614, L622–625 (verified against `eng/dependency_graph.py`) |
| **H-11** | **Closed** | Spine L120–123, AD-16 L1238–1256, L1641, Deferred L1883–1884, `architecture.md` L301 |
| **H-12** | **Closed** | AD-15 L852–856, L896–898, L956–971, AD-18 L1404–1406 |
| **H-13** | **Closed** | Spine L85, L95; `nonconformance-register` NC-36 & L114–123; `SPEC.md` L65, L88; `owner-decisions.md` L13; `prd.md` L19, L34, L39, L492, L633, L659; `prd-addendum` L25; `architecture.md` L133, L380; `project-docs/architecture.md` L366; `FC-DEP-1`, `g2-request`, `gov-1`, `epic-17-context.md` |
| **H-14** | **Closed** | `FC-DEP-1`, `epics.md`, `spec-g8-split-publisher-credential-contract.md`, `gov-1`, `g2-request`, `epic-17-context.md`, `spec-17-1` L576–584 (all 9 LF SHA-256 + Git blobs match) |
| **M-1** | **Closed** | AD-15 L1184–1196 |
| **M-2** | **Closed** *(companion note `RW-PV-02`)* | AD-15 L1152, Deferred L1766, `SPEC.md` L61 & L91, `architecture.md` L399 (`{"type": "required_signatures"}`) |
| **M-3** | **Closed** | AD-5 L224–225, AD-12 L567, Stack L1657, L1662 |
| **M-4** | **Closed** | AD-15 L1224–1227, AD-18 L1343–1346, L1641, Stack L1657–1665, L1711, Deferred L1771 |
| **M-5** | **Closed** | AD-9 L398–399, AD-12 L496–498, AD-18 L1373, L1379, L1398–1399, AD-19 L1527, L1550 |
| **M-6** | **Closed** | AD-15 L923–926, L1093, L1094–1112 |
| **M-7** | **Closed** | AD-12 L473–483, AD-15 L1000–1005, Deferred L1891–1894, `SPEC.md` L50 |
| **M-8** | **Closed** | Deferred L1797–1807, L1827–1828 |
| **M-9** | **Closed** | AD-9 L399–401, AD-15 L1166, AD-18 L1339–1341, L1415–1417, L1641, Deferred L1941–1942 |
| **M-10** | **Closed** | AD-9 L404–406 |
| **M-11** | **Closed** | AD-7 L280, L284–301, AD-12 L551–560, AD-15 L942, L1210–1211, AD-19 L1501, L1594 |
| **M-12** | **Closed** | AD-2 L166–170, AD-3 L186, L189, AD-10 L445–451, L1628 |
| **M-13** | **Closed** | Spine L159, L289–292, L619–622, L791, L1609, L1641, L1657, L1678, L1695, L1743; `nonconformance-register` L3–4, NC-1/2/18/27/36, NC-37–NC-39 |
| **M-14** | **Closed** | Spine Deferred L1771–1772; `project-docs/architecture.md` L70, L76, L341, L350, L353; `planning-artifacts/architecture.md` L44 |
| **L-1** | **Closed** *(register note `RW-PV-03`)* | AD-18 L1329–1330 |
| **L-2** | **Closed** | AD-18 L1315 (`[ADOPTED]`), AD-12 L479–480, AD-15 L995–998, AD-12a L629–631, L1633, L1712 |
| **L-3** | **Closed** | AD-7 L279, L283–284 |
| **L-4** | **Closed** | Spine L34–43, L48; `gov-1` L3 |
| **L-5** | **Closed** | `project-docs/architecture.md` L355 (`HFC0001`, `HFC4001`, `docs/diagnostics/diagnostic-registry.json` link) |

---

## Remaining Findings

### RW-PV-01 · Medium · Newly added `C-1` publisher schemas omit `release_run` member shape/`workflow_path`, and AD-19 sequences `release-publisher-evidence-*` upload before `NuGet/login`

- **Citations:**
  - [`ARCHITECTURE-SPINE.md`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md#L825-L839) (AD-15 `hexalith.publication-started.v1` and `hexalith.publisher-result.v1`)
  - [`ARCHITECTURE-SPINE.md`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md#L1573-L1588) (AD-19 publisher step sequence)
- **Evidence:**
  1. Across the spine, `release_run` takes three distinct closed shapes: 4-member `{repository, workflow_path, run_id, run_attempt}` (AD-9 L411, AD-15 `incident-evidence.json` L1201, AD-19 `publication-candidate.v1` L1483, Deferred L1842), 5-member `{..., conclusion}` (AD-15 ledger L1025), and 6-member `{..., job_results, conclusion}` (AD-15 handoff v3 L895 & deferred sentinel L848). The two new closed schemas added for `C-1` (`hexalith.publication-started.v1` at L826 and `hexalith.publisher-result.v1` at L834) omit the exact member set of `release_run` and do not state whether `release_run.workflow_path` is `.github/workflows/release.yml` (the Release run) or `.github/workflows/release-publish.yml` (where the producer executes), nor do they state that `publisher-result.v1`'s `prepublication_denial`, `github_release_id`, `manifest`, `attestation`, and `assets` reuse the AD-15 handoff v3 projections (`assets: []` when unpublished). Two units (Builds publisher action vs. FrontComposer verifier) could serialize incompatible `release_run` shapes or `workflow_path` values.
  2. AD-19 L1575–1578 states: *"The final manifest binds the attestation bundle or fallback digest, and the publisher uploads `release-publisher-evidence-<run_id>-<run_attempt>` under `if: always()` (and `publication-started-<run_id>-<run_attempt>` immediately before the first external write) per AD-15. Only then may the AD-18 `NuGet/login` exchange occur."* That sequencing places both uploads ahead of `NuGet/login`, contradicting both L1582–1585 immediately below (which places `publication-started-*` after `NuGet/login` and the pre-side-effect recheck, right before creating the draft GitHub Release) and AD-15 L832–837 (where `release-publisher-evidence-*` is an `if: always()` job-end upload carrying post-publication fields `published`, `github_release_id`, and `assets`).
- **Recommended correction (autofix):**
  - In AD-15 L825–839, explicitly bind `release_run` in both `hexalith.publication-started.v1` and `hexalith.publisher-result.v1` to the 4-member coordinate projection `{repository, workflow_path, run_id, run_attempt}` with `workflow_path: ".github/workflows/release.yml"`, and state that `publisher-result.v1`'s `prepublication_denial`, `github_release_id`, `manifest`, `attestation`, and `assets` reuse the exact AD-15 handoff v3 projections (`assets: []` when unpublished).
  - In AD-19 L1575–1588, keep `publish_authorized=true` strictly before `NuGet/login`, keep `publication-started-*` strictly after `NuGet/login` and the pre-side-effect recheck, and place the `if: always()` `release-publisher-evidence-*` upload at job finalization after publication or failure.

---

### RW-PV-02 · Medium · Companion `owner-decisions.md` cites stale pre-update spine digest (`b26a74f5…`) and invalid `require_signed_commits: true` rule name

- **Citations:**
  - [`owner-decisions.md`](https://github.com/Hexalith/Hexalith.FrontComposer/blob/4f25290026aa93e7c73ef90184bce86bb794d7eb/_bmad-output/specs/spec-gov-1/owner-decisions.md#L12) (`OD-1` Closure evidence)
  - [`owner-decisions.md`](https://github.com/Hexalith/Hexalith.FrontComposer/blob/4f25290026aa93e7c73ef90184bce86bb794d7eb/_bmad-output/specs/spec-gov-1/owner-decisions.md#L16) (`OD-5` Closure evidence)
  - Compare with [`SPEC.md`](https://github.com/Hexalith/Hexalith.FrontComposer/blob/06a3fbc92d8e166f53641a666062f69c37268d4b/_bmad-output/specs/spec-gov-1/SPEC.md#L16-L18), [`SPEC.md`](https://github.com/Hexalith/Hexalith.FrontComposer/blob/06a3fbc92d8e166f53641a666062f69c37268d4b/_bmad-output/specs/spec-gov-1/SPEC.md#L64), and [`spec-17-1`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-17-1-reconcile-publication-governance-sources.md#L581)
- **Evidence:**
  1. `owner-decisions.md` L12 (`OD-1`) still requires Product Owner and Release Owner to cite the pre-update spine LF SHA-256 `b26a74f574e7ec622c42793c40a22f4b9e8b846dea4bfce9e10d11fb1826b79c`, whereas `ARCHITECTURE-SPINE.md`, `SPEC.md` (L17, L54), and `spec-17-1` (L581) all now cite `f5d09bb19fd0a0f20d12c08b5fc88d5fa352f672c6e35a802d7b75c7ade71eb2`.
  2. `owner-decisions.md` L16 (`OD-5`) still specifies `require_signed_commits: true` (the non-existent GitHub Rulesets API rule name replaced under `M-2` across the spine, `SPEC.md`, and `architecture.md` with `{"type": "required_signatures"}`), omits `allowed_merge_methods: ["merge"]` (`H-8`), and summarizes `production` branch protection as `main-only` without `protected_branches: false`, `custom_branch_policies: true`, and `{"name": "main", "type": "branch"}` (`H-4`).
- **Recommended correction (autofix):** Refresh `owner-decisions.md` L12 to the final spine LF SHA-256 (after resolving `RW-PV-01`) and align L16 (`OD-5`) with `SPEC.md` L61 & L91.

---

### RW-PV-03 · Low · Legacy `Spine requires` rows `NC-13`, `NC-21`, and `NC-22` in `nonconformance-register-2026-09-08.md` contradict amended AD-13 and AD-18

- **Citations:**
  - [`nonconformance-register-2026-09-08.md`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/nonconformance-register-2026-09-08.md#L29) (`NC-13`, covered by `SCB-3`)
  - [`nonconformance-register-2026-09-08.md`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/nonconformance-register-2026-09-08.md#L40-L41) (`NC-21`, `NC-22`, covered by `SCB-2`)
  - Compare with [`ARCHITECTURE-SPINE.md`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md#L747-L766) (AD-13) and [`ARCHITECTURE-SPINE.md`](file:///home/administrator/projects/hexalith/frontcomposer/_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md#L1328-L1331) (AD-18)
- **Evidence:**
  1. `NC-13` (L29) still directs `CiGovernanceTests.cs` to assert `caller write scopes exactly {contents, id-token, attestations, issues, pull-requests}` and `environment: ${{ inputs.environment-name }}`, contradicting amended AD-18 L1328–1330 (which forbids `issues: write` and `pull-requests: write` per `L-1` and binds `environment: production` directly in `release-publish.yml`).
  2. `NC-21` (L40) and `NC-22` (L41) still direct raw-text regex matching (`match over raw blob text, comment lines included`) and `.hexalith/builds-execution` `ref:` assertion on `release-evidence.yml`, contradicting amended AD-13 L747–766 (strict YAML 1.2 AST parsing and forbidding `.hexalith/builds-execution/` in protected/post-release/recovery workflows per `H-7`).
- **Recommended correction (autofix, preserving historical rows):** Append one concise supersession sentence to the 2026-11-29 entry under `Companion Reconciliation State` in `nonconformance-register-2026-09-08.md` stating that amended AD-18 supersedes `NC-13`'s legacy `issues`/`pull-requests` scopes and `inputs.environment-name` binding and amended AD-13 supersedes `NC-21`/`NC-22`'s raw-text regex and `release-evidence.yml` `.hexalith/builds-execution` rules (refreshing `spec-17-1` L582 if edited).
