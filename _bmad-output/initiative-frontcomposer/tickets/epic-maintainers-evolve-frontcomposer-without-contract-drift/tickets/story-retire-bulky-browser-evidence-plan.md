---
type: "chore"
status: "done"
title: "Retire Bulky Browser Evidence"
ticket: 7
story_id: "15.7"
story_key: "15-7-retire-bulky-browser-evidence"
---

# Retire Bulky Browser Evidence


## Migration provenance

No numbered v6 build record was present for this tracked item..

**Traces:** R5. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

**Superseded (2026-10-23):** done — [`spec-evidence-storage-simplification.md`](../../../../implementation-artifacts/spec-evidence-storage-simplification.md) removed all committed evidence (including `evidence/story-13-6`) outright, without a retirement manifest or external retrieval. Git history keeps the old objects until a separately confirmed rewrite. The text below is history only.

As a framework maintainer,
I want selected bulky browser output removed from the current source tree after its consumers are migrated,
So that updated checkouts shrink while accepted accessibility proof and attempt dispositions remain verifiable.

**Requirements coverage:** PRD §7 evidence lifecycle; supporting NFR-6, NFR-7 and NFR-11. Preserve source-owned visual baseline snapshots, the release ledger, and all separately owned approval gates.

**Dependencies and ownership:** Story 15.6 and the approved [2026-10-21 storage amendment](../../../sprint-change-proposal-2026-10-21/sprint-change-proposal-2026-10-21.md). FrontComposer owns the exact `evidence/story-13-6` retirement manifest, dated preservation amendments, external retrieval checks and validator/result-link migration. EventStore alone owns its P1R/OQ8 packets; the general migration conditions below do not authorize cross-repository deletion.

**Acceptance Criteria:**

1. Create a bounded retirement manifest listing the exact paths, sizes, original hashes and commit identities, consuming readers, retained small fixtures, external artifact identities, and reason. Group repeated paths by shared artifact identity while preserving logical attempt identities and original outcomes. Keep a compact one-to-one path mapping for removed paths; externalize an oversized detailed inventory behind its own verified reference.
2. Amend preservation/frozen storage obligations through the dated owner process. Preserve original receipts and subjects; append a migration record. Do not regenerate or repin historical evidence to make it appear unchanged.
3. Upload or identify durable acceptance-relevant bytes and verify retrieval from a clean environment. Historical Git objects may be the explicitly selected source for legacy checks only when availability and verification are demonstrated; a shallow/default checkout cannot silently assume those objects exist.
4. Move content needed for ordinary unit tests into bounded offline fixtures with the same positive and hostile cases. Exact-historical-byte tests use explicit verified materialization. OQ8 directories remain outside the initial removal set unless this work proves their migration safe.
5. Remove the enumerated tracked output using `git rm` in its owning repository after dependent checks pass. Preserve any needed local diagnostic copy outside the checkout first. Do not run a blanket evidence deletion, history rewrite, object-store cleanup, or nested submodule update.
6. Re-run the affected tests and evidence validators on the post-removal candidate in a clean checkout using the approved external retrieval path. Report pre/post tracked bytes, remaining oversized files, removed duplicate checkout bytes, and unresolved consumers. Update owner-approved root-declared submodule pointers in a later owning-repository change; never sweep other workspaces recursively.

**Current reconciliation (2026-10-21):** Backlog. Approval establishes this work package, not completed cleanup or renewed accessibility acceptance. Source-owned baseline snapshots remain tracked; archive parts, raw reports and run screenshots are removal candidates only through the exact-path manifest and passing consumer checks. Git history remains intact.
