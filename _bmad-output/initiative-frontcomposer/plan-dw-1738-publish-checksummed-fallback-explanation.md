---
title: "Publish the checksummed attestation fallback explanation (DW-1738)"
type: bugfix
ticket: ""
created: "2026-12-08"
status: built
baseline_revision: "f156e72d60d4eb67f05624d5af398a2ea35b5482"
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: []
review_loop_iteration: 0
context: ["AGENTS.md", "docs/release-trusted-publishing.md"]
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem:** The prepared candidate includes an attestation-unavailable explanation, but Semantic Release does not attach it and the checksum inventory does not include it. A reconciler therefore cannot establish which bytes were retained with a fallback-approved publication.

**Approach:** Write the final form of the explanation before checksumming. Publish that exact optional asset and require the prepared fallback candidate to carry one matching checksum for those bytes. The existing independent reconciliation already retrieves Markdown assets and checks the downloaded bytes against the checksum inventory. Do not alter the sealed authorization schema, approval rules, workflows, or attested releases.

</frozen-after-approval>

## Implementation Notes

The production and nonpublishing explanations retain their existing distinct
texts and explicitly state they do not confer approval. The existing clean
candidate setup removes stale notes. Only a fallback-approved candidate must
supply the checksum and nonempty note before publisher verification and push.
A missing or mismatched note is recorded as post-seal verification divergence.
The candidate descriptor binds both files to the exact run and attempt. The
release config uses the exact asset path, not a broad Markdown glob. These
sources are already inputs to the fallback approval fingerprint, so an
approval must match the new candidate fingerprint as usual.

## Review Triage Log

## Verification

- Focused prepare, restored-candidate and pre-push regressions passed, 3/3. The prepare test ran the real checksum CLI in a disposable workspace for production fallback, local fallback, and an attested candidate. It validated both evidence hashes in the candidate descriptor and rejected note mutation after bundling.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests.eng.test_release_prepublish tests.eng.test_release_contract tests.eng.test_release_disposition` passed, 94/94. The integrated rerun with adjacent release evidence changes passed, 95/95.
- Scoped `git diff --check` passed. No hosted release or push was attempted.
