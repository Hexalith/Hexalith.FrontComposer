---
type: "chore"
status: "done"
title: "External Browser Artifacts And Bounded Accessibility Receipts"
ticket: 6
story_id: "15.6"
story_key: "15-6-external-browser-artifacts-and-bounded-accessibility-receipt"
---

# External Browser Artifacts And Bounded Accessibility Receipts


## Migration provenance

No numbered v6 build record was present for this tracked item..

**Traces:** R5. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

**Superseded (2026-10-23):** done — superseded by the owner's evidence policy (PRD §7) and [`spec-evidence-storage-simplification.md`](../../../../implementation-artifacts/spec-evidence-storage-simplification.md). Browser proof is a CI workflow artifact plus the story record; no external store, receipts or admission budgets are built. The text below is history only.

As a framework maintainer,
I want browser proof stored once outside Git with a bounded candidate-bound receipt,
So that accessibility verification stays reviewable across retries without retaining every report copy in the checkout.

**Requirements coverage:** PRD §7 evidence-storage constraint; supporting NFR-6 privacy, NFR-7 evidence determinism and NFR-11 accessibility testing. Preserve UX-AE-1 and the original AE-01–AE-09 acceptance semantics. No new UI behavior.

**Dependencies and ownership:** Approved [2026-10-21 storage amendment](../../../sprint-change-proposal-2026-10-21/sprint-change-proposal-2026-10-21.md); coordinated Hexalith.AI.Tools `/pushall` rollout under that amendment; existing Story 13.6 and 13.7 output/validators. Coordinate File Lists and planning integrity with Story 15.1 without reopening completed implementation decisions. FrontComposer owns browser output, references, ignore patterns, and validator adaptation; the distributable skill belongs to Hexalith.AI.Tools.

**Acceptance Criteria:**

1. Configure existing output variables (`FC_E2E_OUTPUT_DIR`, `FC_E2E_HTML_REPORT_DIR`, `FC_E2E_JSON_PATH`, `FC_E2E_JUNIT_PATH`) from one external run root. Keep source-owned `specimen-accessibility.spec.ts-snapshots` fixtures tracked. Reuse existing test runners and validators.
2. Validate the actual HTML/JUnit/JSON/state/screenshot evidence from the materialized artifact. Preserve browser/run/test/retry binding, PNG checks, and final-successful-attempt selection. An earlier failed retry, different engine, or altered screenshot never establishes the accepted attempt.
3. Commit one bounded summary/receipt per attempt and one selected-result reference. Record failed/interrupted dispositions without copying their full reports. Publish retained full output with explicit retention before claiming durable evidence.
4. Remove any automation that splits run archives to meet a Git per-file limit. Check sizes before Git staging and apply matching generated-evidence ignore patterns after re-inclusions. The existing report-root check may remain as a producer diagnostic; it does not substitute for aggregate admission.
5. AE-01–AE-09, required manual assistive-technology/device evidence, opt-in UX review disposition, and separately owned approval gates keep their exact acceptance semantics.

**Budgets and durability:** Committed attempt metadata totals at most 10 MiB; any command excerpt is at most 2,048 UTF-8 bytes. Automatic admission warns and omits blobs over 10 MiB, generated artifact types regardless of size, and generated-evidence selections over 50 MiB per commit, selecting complete summary/receipt groups. Diagnostics default to 30-day retention; enduring accepted proof requires durable immutable retrieval, and active failures/holds retain required bytes until disposition. Redaction precedes all storage. A split archive or renamed/paged packet cannot evade these limits.

**Current reconciliation (2026-10-21):** Backlog. Administrator approved the complete course-correction proposal with “approve” in the conversation. This work does not reopen Stories 13.6/13.7 or grant Product, FLUENT-APP-1, OI-16 or G-4 approval. Story 15.7 removes selected tracked output only after migration and verification.
