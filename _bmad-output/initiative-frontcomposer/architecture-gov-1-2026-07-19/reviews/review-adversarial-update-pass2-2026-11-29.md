# Adversarial Divergence Review (Pass 2) — GOV-1 Architecture Spine & Parent Projection (2026-11-29 Update Pass)

- **Reviewer lens:** Adversarial Divergence Reviewer (*construct two units one level down that each obey every AD to the letter yet still build incompatibly — clashing shared-data shapes, two owners of one entity, conflicting state-mutation paths*)
- **Date:** 2026-11-29
- **Targets reviewed (read-only):**
  - `_bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md` (Pass 2 revision, 1,591 lines)
  - `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` (Pass 2 revision, 513 lines)
- **Cross-checked against repo baseline (read-only):** `eng/dependency_handoff.py`, `eng/release_disposition.py`, `tests/eng/test_release_disposition.py`
- **Verdict:** **FAIL**
- **Finding counts:** `0 Critical`, `1 High`, `2 Medium`, `1 Low`

---

## Executive Summary

The Pass 2 amendments close **8 of the 10** Pass 1 High/Medium findings completely (`ADV-1`, `ADV-2`, `ADV-3`, `ADV-4`, `ADV-5`, `RW-01`, `RW-02`, `CF-U2`, plus Pass 1 Low findings `ADV-7`, `RW-03`, `RW-04`, `CF-U3`, `CF-U4`, `CF-U5`), with `architecture.md` staying cleanly synchronized with `ARCHITECTURE-SPINE.md`.

However, adversarial pair construction against the updated clauses finds **1 High** finding (incomplete closure of `CF-U1`), **2 Medium** findings (a cryptographically impossible PR-gate clause introduced while closing `ADV-6`, and a Priority 3 vs. Priority 5 collision on valid `deferred.json` + `review_state: "unexpected-approval"`), and **1 Low** cross-reference slip:

1. **`ADV2-2` (`[HIGH]`, `CF-U1` STILL OPEN):** AD-15 and AD-18 still omit the real GitHub Actions Jobs API payload where skipping a reusable-workflow caller job (`release: uses:`) omits **both** `release` and `release / publish-publication-candidate` from the `jobs` array (proven by `tests/eng/test_release_disposition.py:164–179`), causing conforming verifiers to diverge between `missing-artifact` (incident) and `gate-frozen` / `no-releasable-commits` (non-incident) on the mandatory GOV-1 conformance path.
2. **`ADV2-1` (`[MEDIUM]`, `ADV-6` PARTIALLY OPEN):** AD-12's new same-repository `release` PR-gate rule permits `row.reusable.commit == candidate` in the PR introducing `release-publish.yml`, which is a cryptographically impossible SHA-1 cycle in Git and contradicts the very next sentence requiring `release-publish.yml` to land first on `main`.
3. **`ADV2-3` (`[MEDIUM]`, residual seam from `ADV-1A`/`RW-02`):** A structurally valid `release-verification-handoff.deferred.json` paired with `review_state: "unexpected-approval"` is disqualified from AD-15 Priority 2, after which Unit A routes it to Priority 3 (`missing-artifact`) while Unit B routes it to Priority 5 (`non-compliant`).
4. **`ADV2-4` (`[LOW]`):** AD-18 L1164–L1165 cites `compliant-candidate` under Priority 6 instead of Priority 1 (and pre-existing cosmetic `RW-05` omits `[ADOPTED]` on AD-18 L1060).

Closing `ADV2-2` (High) and the two Medium seams (`ADV2-1`, `ADV2-3`) requires three surgical wording edits and will bring the spine to `PASS`.

---

## Pass 1 Finding Verification Matrix (High & Medium)

| Pass 1 ID | Pass 1 Severity | Pass 2 Status | Verification Evidence |
| --- | --- | --- | --- |
| **ADV-1** (1A + 1B) | High | **CLOSED** *(residual Medium seam in `ADV2-3`)* | 1A: AD-18 (L1157–L1165) and AD-15 Priority 2–3 (L907–L912) explicitly evaluate AD-18 failures at Priority 5 without preempting Priority 1–3 (only the `deferred.json` + `unexpected-approval` carve-out leaves `ADV2-3`). 1B: AD-12 Activation (L424–L431) explicitly pins `head_sha^1` as active policy for `post_release`/`incident_recovery` closure authorization and fallback `release_owner_logins`, while retaining `ci_handoff.dependency_policy.commit` whenever `ci_handoff` exists. |
| **ADV-2** (2A + 2B + 2C) | High | **CLOSED** | 2A: AD-15 (L828–L831, L876, L893–L894) widens inconclusive external inspection to `publication_started == true` OR any non-`skipped` publisher job. 2B: AD-15 (L831–L835, L880–L881, L918, L921–L925) tightens `gate-frozen` to `builder in {success, skipped}` and routes failed/cancelled builder under non-`"true"` gate to Priority 5 `non-compliant` with `prepublication_denial: null`. 2C: AD-15 (L779–L782, L835–L838, L876, L880, L890–L898, L918–L919) replaces prose with closed 5-clause Priority 1 predicate (a)–(e) and routes non-`skipped` publisher under non-`"true"` gate or null `release_plan` with verified zero external bytes to Priority 5 `non-compliant` (`phase: "publisher"`). |
| **ADV-3** (1–4) | High | **CLOSED** | (1) `verification.release_run` pinned to exact 4-member `{repository, workflow_path, run_id, run_attempt}` (Deferred L1492–L1494, L1539–L1540). (2) `verification.ledger_artifact` added (Deferred L1492–L1497, L1541–L1542) and AD-15 L856–L859 pins `release-ledger-record-<run_id>-<run_attempt>` / `release-ledger-record.json`. (3) `publish_gate_variable` explicitly typed nonempty JSON string or `null` (never boolean) across AD-15 (L738–L740, L784–L786, L863–L864, L876–L883) and Deferred (L1490–L1491, L1545). (4) Hostile check `producer.head_sha` and output `base_commit`/`head_sha` bound cleanly (Deferred L1504–L1515), ambiguous `"non-review/"` removed, and Builds action count `>= 1` mandated (L1534–L1535). |
| **ADV-4** (4A + 4B) | High | **CLOSED** | 4A: AD-18 (L1107–L1112) and AD-15 (L809–L811, L879–L883, L913–L925) require `release_run.run_attempt == 1` for all non-incident dispositions and route `run_attempt > 1` to Priority 5 (or Priority 1 if triggered). 4B: AD-18 (L1092–L1105) separates `environment_protection: null` (API unavailable/malformed) from `deployment_branch_policy: null` (valid 200 OK, fails compliance), pins `branches` for both GitHub modes plus `deployment-branch-policies`, and L1145–L1155 pins the exact compliance predicate across publisher-ran, skipped-publisher, and GOV-1 conformance paths. |
| **ADV-5** (1 + 2) | Medium | **CLOSED** | (1) AD-15 (L733–L737, L748–L750) removes `"dispatched commit input"`, requires `sentinel.candidate` to read `github.sha` and equal authenticated Release API `head_sha` whenever valid 40-hex, rejects `candidate: null` when API `head_sha` is valid, and pins `ledger.candidate` to that value. (2) AD-15 (L727–L730) authenticates `job_results` directly against Jobs API (and against active-policy-authorized `release.yml` when on `refs/heads/main`), never against an unauthenticated off-`main` workflow blob. |
| **ADV-6** | Medium | **STILL OPEN** *(re-scoped as `ADV2-1`)* | `(caller.blob_sha256, reusable.blob_sha256)` uniqueness in `evaluator_authorizations.release` (AD-12 L447–L449), `reusable_blob_key` sort key (L444–L446), and `eng/dependency_handoff.py` G-8 delta phrasing (AD-13 L627–L629, `architecture.md` L272–L274) are closed. However, AD-12 L478–L480 introduces a cryptographically impossible `(or candidate in the PR introducing that release-publish.yml blob)` PR-gate clause (`ADV2-1`). |
| **RW-01** | Medium | **CLOSED** | AD-18 (L1092–L1105) attaches API-unavailability `null` strictly to top-level `environment_protection` and distinguishes valid 200 OK `deployment_branch_policy: null`. |
| **RW-02** | Medium | **CLOSED** *(residual Medium seam in `ADV2-3`)* | AD-18 (L1157–L1165) aligns failure precedence with AD-15 Priority 1–3; only the `deferred.json` + `unexpected-approval` interaction between Priority 3 and Priority 5 remains (`ADV2-3`). |
| **CF-U1** | Medium | **STILL OPEN** *(escalated to `ADV2-2`, High)* | AD-15 (L815–L822) and AD-18 (L1126–L1131) added caller-level `release` with `conclusion: "skipped"`, but still fail to admit the real GitHub Actions API payload where a skipped `uses:` caller job omits **both** `release` and `release / publish-publication-candidate` from the `jobs` array (`ADV2-2`). |
| **CF-U2** | Medium | **CLOSED** | AD-18 (L1107–L1112) and AD-15 (L809–L811, L879–L883, L913–L925) mandate `release_run.run_attempt == 1` for all non-incident dispositions, eliminating cross-attempt `/approvals` leakage. |

*(Pass 1 Low confirmation: `ADV-7` CLOSED at AD-8 L289–L299; `RW-03` CLOSED at AD-15 L778–L779 & L822; `RW-04` CLOSED at AD-13 L646–L648; `CF-U3` CLOSED at AD-18 L1092–L1105; `CF-U4` CLOSED at AD-15 L733–L737; `CF-U5` CLOSED at AD-13 L627–L629 & `architecture.md` L272–L274; pre-existing cosmetic `RW-05` — missing `[ADOPTED]` tag on AD-18 L1060 — remains untouched.)*

---

## Remaining Findings (Pass 2)

### ADV2-2 — `[HIGH]` (`CF-U1` STILL OPEN) Verified skipped-publisher rule omits the real GitHub Actions Jobs API payload where a skipped `uses:` caller job omits BOTH `release` and `release / publish-publication-candidate`

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-15 (L814–L822, L881–L882, L909–L912), AD-18 (L1125–L1134, L1142–L1143), Deferred (L1488–L1497, L1536–L1548)
  - Repo baseline evidence: `eng/release_disposition.py` (L90–L106), `tests/eng/test_release_disposition.py` (L164–L179)

#### Adversarial Pair
In GitHub Actions, when `release.yml` defines `release:` as a reusable-workflow call (`uses: ./.github/workflows/release-publish.yml`) guarded by a job-level `if:` (or gated by an upstream `needs:` failure/skip), `GET /repos/{owner}/{repo}/actions/runs/{run_id}/attempts/{attempt}/jobs` frequently omits **both** `release` and `release / publish-publication-candidate` from the `jobs` array completely — returning only `[verify-source, release / build-publication-candidate, emit-verification-handoff]`. This exact API payload is already codified as the passing `no-releasable-commits` fixture in `tests/eng/test_release_disposition.py:164–179`.

Yet AD-15 (L815–L822) and AD-18 (L1126–L1127) recognize **only two** API shapes:
1. `release / publish-publication-candidate` present with `conclusion: "skipped"`, OR
2. caller-level `release` job present with `conclusion: "skipped"` (omitting inner jobs),

and AD-15 L820–L822 explicitly states: *"A missing or duplicate role outside that verified caller skip ... fails closed as `missing-artifact`."*

Construct a `gate-frozen` Release run (`HEXALITH_RELEASE_PUBLISH_ENABLED="false"`, `builder: success`, `release_run.job_results.release: "skipped"`, `approvers: []`, zero external bytes) — or a `no-releasable-commits` / `builder-failed` run — where GitHub Actions' Jobs API returns `[verify-source(success), release / build-publication-candidate(success), emit-verification-handoff(success)]` with neither `release` nor `release / publish-publication-candidate`:
- **Unit A (obeys AD-15 L815–L822 & AD-18 L1126–L1127 literally):** Finds neither `release / publish-publication-candidate` nor `release` in the Jobs API array, treats the publisher role as missing outside the two allowed shapes, and emits **`disposition: "missing-artifact"`** (`incident: {kind: "missing-artifact", phase: "handoff"}`). This also causes the mandatory GOV-1 conformance gate's `gate_frozen_release` verification to fail.
- **Unit B (aligns with GitHub Actions runtime reality and `eng/release_disposition.py:90–106`):** Recognizes absence of both `release` and `release / publish-publication-candidate` in the Jobs API, corroborated by `release_run.job_results["release"] == "skipped"` and zero publication-capable jobs in the Jobs API, as a verified skipped publisher, and emits **`disposition: "gate-frozen"`** (`incident: null`, `actors.environment.review_state: "not-requested"`, `approvers: []`).

*(Minor companion fix on AD-15 L816: change `GET /actions/runs/<run_id>/jobs` to the attempt-scoped endpoint `GET /actions/runs/<run_id>/attempts/<run_attempt>/jobs`.)*

#### Required Tightening
In AD-15 (L815–L822) and AD-18 (L1125–L1131), define **verified skipped publisher** (`publisher_conclusion == "skipped"`, never entered `production`) as any of the **three** authenticated `GET /actions/runs/<run_id>/attempts/<run_attempt>/jobs` shapes:
1. `release / publish-publication-candidate` present with `conclusion: "skipped"`,
2. caller-level `release` present with `conclusion: "skipped"` (inner jobs omitted), OR
3. both `release` and `release / publish-publication-candidate` absent from the Jobs API array, with zero other publication-capable jobs present and `release_run.job_results["release"] == "skipped"` corroborated by the authenticated upstream job conclusions / non-`"true"` gate / null `release_plan` / failed `verify-source` or `builder`.

---

### ADV2-1 — `[MEDIUM]` (`ADV-6` PARTIALLY OPEN) AD-12 PR-gate clause `(or candidate in the PR introducing that release-publish.yml blob)` is cryptographically impossible and contradicts L481–L483

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-12 (L478–L483), AD-8 (L283–L285)

#### Adversarial Pair
AD-12 L478–L483 reads:
> *"For a FrontComposer same-repository `release` row, `row.reusable.commit` must be an already-merged ancestor of `event_base` **(or `candidate` in the PR introducing that `release-publish.yml` blob)** whose committed `release-publish.yml` blob hashes to `row.reusable.blob_sha256` (no fixture fallback for `reusable`; a new `release-publish.yml` lands first on `main` without release eligibility, is then authorized in a policy-only commit citing that merged commit, and activates for subsequent candidates once that policy becomes the active base)."*

In Git, a file committed inside `candidate` (`eng/dependency-graph-policy.json`) **cannot contain `candidate`'s own SHA-1 commit hash** (SHA-1 preimage cycle; additionally, on a PR `candidate` is `github.sha`, GitHub's ephemeral merge commit). The clause also directly contradicts the parenthetical two lines later (L481–L483), which states that a new `release-publish.yml` lands first on `main` without release eligibility and is authorized afterward in a policy-only commit citing that merged commit.

Construct a 2-commit PR where Commit 1 modifies `.github/workflows/release-publish.yml` (producing commit SHA `C1`) and Commit 2 updates `eng/dependency-graph-policy.json` with `row.reusable.commit = C1` (so `C1` is an ancestor of `candidate`, not equal to `candidate`, and not an ancestor of `event_base`):
- **PR-Gate Unit A (literal `is_ancestor(commit, event_base) or commit == candidate`):** Rejects the PR because `C1` is neither an ancestor of `event_base` nor equal to `candidate` (and `commit == candidate` is unreachable dead code).
- **PR-Gate Unit B (interprets the parenthetical as allowing any ancestor of `candidate` on the PR branch so the clause is reachable):** Accepts the 2-commit PR — permitting unmerged commit `C1` to enter `eng/dependency-graph-policy.json` (which breaks on rebase/squash and violates L481–L482's "lands first on `main`" sequence).

#### Required Tightening
Delete `(or candidate in the PR introducing that release-publish.yml blob)` from AD-12 L479–L480 so `row.reusable.commit` is strictly an already-merged ancestor of `event_base` whose committed `release-publish.yml` blob hashes to `row.reusable.blob_sha256`, matching L481–L483 cleanly.

---

### ADV2-3 — `[MEDIUM]` Valid `release-verification-handoff.deferred.json` paired with `review_state: "unexpected-approval"` collides between AD-15 Priority 3 (`missing-artifact`) and Priority 5 (`non-compliant`)

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-15 (L709–L714, L746–L757, L877–L880, L905–L920), AD-18 (L1157–L1165)

#### Adversarial Pair
Construct a Release run where `verify-source` fails `select-ci` (no CI handoff authenticated), the publisher is verified `skipped`, `publication_started == false`, zero external bytes exist, and the run uploads a completely valid, coordinate-matched `release-verification-handoff.deferred.json` as the sole normative member — **while simultaneously** `GET /actions/runs/<run_id>/approvals` returns a nonempty `approvers` array for `production` (for example, a `run_attempt == 2` re-run whose Attempt 1 received a `production` approval before failing), yielding `actors.environment.review_state == "unexpected-approval"`.

Both conforming verifiers evaluate:
- **Priority 1:** False (`publication_started == false`, zero external bytes, publisher skipped).
- **Priority 2 (`deferred-no-ci-handoff`):** Disqualified because `review_state == "unexpected-approval"` (AD-15 L751–L752, L877, L906; AD-18 L1162–L1163).

They then diverge at **Priority 3 vs. Priority 5**:
- **Unit A (follows AD-15 L709–L714, L885, Priority 3 L909–L911 literally):** Because Priority 2 did not match, the phase-required Release handoff members (`release-verification-handoff.json` + `dependency-release-handoff.json`) are absent from the archive -> triggers Priority 3 and emits **`disposition: "missing-artifact"`** (`incident: {kind: "missing-artifact", phase: "handoff"}`).
- **Unit B (follows AD-15 L753–L757 + AD-18 L1158–L1163 literally):** Notes that L753–L757 omits `unexpected-approval` from the deferred sentinel's `missing-artifact` triggers and that AD-18 L1158–L1163 explicitly routes `review_state: "unexpected-approval"` to Priority 5 while disqualifying Priority 2 -> skips Priority 3 and emits **`disposition: "non-compliant"`** (`incident: {kind: "non-compliant", phase: "publisher"}`).

#### Required Tightening
In AD-15 L753–L757 and Priority 3 (L909–L912), explicitly state that a structurally valid, coordinate-matched `release-verification-handoff.deferred.json` disqualified from Priority 2 *solely* by `review_state: "unexpected-approval"` does **not** trigger Priority 3 `missing-artifact` and instead falls through to Priority 5 **`non-compliant`** (`incident: {kind: "non-compliant", phase: "publisher"}`), aligning AD-15 with AD-18 L1158–L1163.

---

### ADV2-4 — `[LOW]` Editorial cross-reference slip in AD-18 L1164–L1165 (`compliant-candidate` cited under Priority 6 instead of Priority 1)

- **References:**
  - `ARCHITECTURE-SPINE.md`: AD-18 (L1164–L1165) vs. AD-15 (L899–L900, L921–L925)

AD-18 L1164–L1165 states: *"and it always disqualifies Priority 4 (`rejected-before-publication`) and Priority 6 (`gate-frozen`, `no-releasable-commits`, `compliant-candidate`)."* Under AD-15, `compliant-candidate` is evaluated exclusively inside **Priority 1** (L899–L900), while Priority 6 (L921–L925) contains only `gate-frozen` and `no-releasable-commits`. No behavioral divergence occurs because `compliant-candidate` in AD-15 L883 independently requires `run_attempt == 1`, `review_state: "approved"`, and compliant `environment_protection`. Reword to *"disqualifies `compliant-candidate` (at Priority 1), Priority 4 (`rejected-before-publication`), and Priority 6 (`gate-frozen`, `no-releasable-commits`)."* *(If touching AD-18, optionally add the missing `` `[ADOPTED]` `` tag to L1060 per Pass 1 `RW-05`.)*

---

## Pass 2 Attack-Surface Matrix

| Surface | Pass 2 Status | Findings |
| --- | --- | --- |
| 1. AD-12 Activation (`post_release`/`incident_recovery`, same-repo `release` PR-gate & uniqueness) & AD-13 wire vs. policy lookup | Activation & wire/policy lookup clean; 1 PR-gate contradiction | `ADV2-1` (Medium) |
| 2. AD-15 Priority 1..6 closed predicate, `deferred-no-ci-handoff` sentinel, `publish_gate_variable` string\|null, `release-ledger-record-<run_id>-<run_attempt>` | Priority 1..6, sentinel `candidate`/off-`main`, string\|null typing, and ledger artifact clean; 1 Priority 3 vs. 5 seam + 1 skipped-caller API gap | `ADV2-2` (High), `ADV2-3` (Medium) |
| 3. AD-18 `environment_protection` nullability & branch modes, `run_attempt == 1`, verified caller-skipped publisher, Priority 5 alignment | Nullability, branch modes, compliance predicate, and `run_attempt == 1` clean; absent-caller-job API shape still missing + 1 Low cross-ref slip | `ADV2-2` (High), `ADV2-4` (Low) |
| 4. Deferred GOV-1 conformance equality map (`verification.release_run`, `verification.ledger_artifact`, `checks` scoping, Builds action count >= 1, mixed CI/Release pins) | **Clean — 0 divergences found** | — |
| 5. AD-4/AD-8 4-tuple logical diff key and `changes[*].key` | **Clean — 0 divergences found** | — |
