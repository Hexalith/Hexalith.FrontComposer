---
title: 'Pin Post-Release Verification and Preserve Incident Evidence'
type: feature
ticket: 8
created: '2026-12-06'
status: draft
baseline_revision: 'e786ec18fc01bb2c2e5a4c3ba47fc856064a44dd'
route: full
route_source: auto
risk: high
review: ''
review_source: ''
lenses_ran: []
review_loop_iteration: 0
context:
  - _bmad-output/initiative-frontcomposer/architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md
  - _bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md
  - docs/release-incident-response.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R6 (FR-24, exact release bytes). [Live v7 entry 8](tickets.toml), [AD-15](../../../architecture-gov-1-2026-07-19/architecture-gov-1-2026-07-19.md#ad-15--adopted-release-to-verifier-handoff-preserves-the-original-candidate), and [Story 17.2 closure](story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md#product-owner-closure-receipt--2026-12-06) govern this draft.

Make verification independent of candidate code and later branch changes. Preserve failed attempts even when the publication handoff never arrived. Only a separate, approved recovery stage may write immutable incident evidence.

## Boundaries & Constraints

**Always** reuse immutable GitHub assets and the existing REL-AI-1 ledger when sufficient. Run artifacts are replay material, not durable evidence or authority. Preserve the 17.2 receipt and approved runbook bytes.

**Never** reauthorize publication or retry, alter GOV-I/G-8, dispatch either stage for this plan, backfill history (17.14), decide ledger acceptance (17.13), or take over handoff/publisher work (17.3–17.7). The legacy `release-evidence-recovery.json` selector is read-only replay, not incident preservation.

## I/O & Edge-Case Matrix

| Trace | When | Then |
|---|---|---|
| R6 | A Release completes or starts | Verify the original candidate and external GitHub/NuGet bytes using only the exact authorized verifier closure. |
| R6 | Start is authenticated, external bytes are zero, and a required archive is missing | Emit Priority 1 `partial-publish-incident`, append the incident, and require preservation. A later green observation cannot clear it. |
| R6 | External effects contradict the marker, or mandatory bytes/signatures diverge | Fail the full compliant check and apply AD-15 precedence. A missing handoff never masks Priority 1. |
| R6 | A separately approved recovery is required | Preserve original bytes and supported absences in the reserved, run-bound immutable prerelease. A crash leaves prior state intact. |
| R6 | Durable release and ledger evidence already suffice | Reference and append to existing evidence without duplicating it or introducing another store. |

</frozen-after-approval>

## Code Map

- **FrontComposer** owns `eng/dependency-graph-policy.json`, closure semantics in `eng/workflow_source_closure.py`, candidate/handoff contracts in `eng/{dependency_handoff,publication_candidate}.py`, byte/signature checks in `eng/release_contract.py`, and observation semantics shared with `eng/{release_disposition,release_evidence}.py`. Reuse these contracts, not the current runtime's checkout-and-execute pattern.
- **Builds** owns shared pinned action implementation and tests. `Github/split-publication/` supplies pieces, not an accepted verifier/recovery closure. Release and verifier currently reference legacy Builds `360a2b9c4e96809365a7de785be9a68152d5ac28`. Neither that SHA, the catalog gitlink, nor the AD-16 lineage anchor substitutes for `EXT-BUILDS-1`.
- **CiCd** owns delivery policy and managed workflow/config/gitlink changes. FrontComposer owns module-specific caller requirements and evidence rules. This checkout lacks `.github/hexalith-ci.json`. Resolve delivery with CiCd rather than assuming adoption or hand-editing workflow pins. `.github/workflows/release-evidence.yml` still loads checked-out helpers, its seven `post_release` policy rows name an unreachable reusable, and `.github/workflows/release-incident-preservation.yml` and its policy stage are absent.

## Tasks & Acceptance

- [ ] After 17.3–17.7 supply the split topology, descriptor, v3 handoff and publisher-owned artifacts, have Builds/CiCd produce exact caller/action blobs. In `eng/dependency-graph-policy.json` admit reviewed `post_release` and `incident_recovery` closures (`reusable: null`) first, activate callers later against the actual prior base. Reject same-change authorization. Keep historical Release policy distinct from verifier/recovery stage policy (`head_sha^1`, or `event.before` for verifier replay).
- [ ] For `release-evidence.yml`, deliver a read-only, candidate-free verifier with executable helpers bundled in literal-commit actions. Authenticate run/attempt, jobs, stage pins, raw archives and independent CI copy. Verify manifest and attestation or approved fallback, mandatory immutable GitHub assets, and NuGet repository signatures. All normalized package members other than the valid root signature must match. Consume 17.6's total classifier and emit the typed `release-ledger-record.json` on failure too. Duplicate observation keys must be byte-identical. Use the existing append-only ledger path, never a write token in the verifier.
- [ ] For `release-incident-preservation.yml`, deliver candidate-free live-`main` owner dispatch with AD-18 `production` approval pre-write, closed run coordinates and only `contents: write` plus required reads. Both stages use GitHub-hosted `ubuntu-24.04`. Recovery has no NuGet mutation, OIDC, secrets, or product authority. Authenticate original candidate (Release API SHA fallback only when allowed). Write solely below `release-evidence/incident/<release-id>-<attempt>/<recovery-id>-<attempt>`. Validate all 12 slots in `incident-evidence.json`, including raw marker and publisher archive ZIPs. Account for all prior recoveries without adopting, replacing or deleting them. Require an independent byte-for-byte, non-draft, immutable read-back before any real retry.

## Implementation Notes

## Plan Change Log

## Review Triage Log

## Verification

- Run `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s tests/eng -p 'test_release*.py'` and `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_{workflow_source_closure,dependency_handoff,dependency_graph,publication_candidate}.py` in Bash. Add `tests/eng/test_release_incident_preservation.py` and share the Priority 1 regression with 17.6. Use committed blob fixtures, fake Actions/GitHub/NuGet reads, and a recording writer with network disabled.
- Assert no writes from verification and only new reserved-namespace writes from recovery. Cover expired/malformed/duplicate artifacts, stale pins/approvals, exact hashes and original ZIP bytes, present/quarantined/absent slots with API/error proof, signature/member mismatch, crash and subsequent inventory, tampered asset, mutable/draft read-back, and package/version selection ignoring incident tags. Require support-safe diagnostics. Replay approved retained snapshots read-only when available. A synthetic transcript tests parsing, not cryptographic signature validity.
- Record exact inputs, closure digests, test results and independent fixture review. Fixtures prove behavior, not an actual immutable evidence Release, live environment controls, or permission to retry. Do not write a real ledger observation, upload recovery evidence, or dispatch a workflow to produce this proof. See [GitHub's immutable Release and asset verification](https://docs.github.com/en/code-security/how-tos/secure-your-supply-chain/secure-your-dependencies/verify-release-integrity) for read-only corroboration if retained hosted evidence exists.

## Open Questions

1. **Builds owner + Release Owner, with Architect review.** Accept an exact AD-16 `EXT-BUILDS-1` SHA and the literal action pins for each verifier/recovery closure, or keep integration held. No accepted successor or active target rows were found. Any out-of-lineage contingency needs its own dated decision.
2. **CiCd + FrontComposer workflow owners.** Which owner-approved path delivers the exact callers for the current unadopted module? Use an explicitly agreed legacy delivery route or wait for separately approved adoption. Neither bypasses prior-base activation or changes publication authorization.
3. **Release Owner/admin + Security.** Confirm the active owner set, no-bypass merge-only `main`, `production` reviews, Release immutability and independent verifier before any separately authorized recovery. Security must clear original bytes for the destination or keep them in restricted custody and hold preservation. A redacted copy does not satisfy an original-byte slot. The approved runbook synopsis omits the two publisher ZIP slots. Use AD-15's full list and route any runbook edit for separate exact-byte approval.

Leave the fresh NC-35 deny-only gate readback and G-8 approval to their existing owners and workflow. No exception or re-enable decision is implied.
