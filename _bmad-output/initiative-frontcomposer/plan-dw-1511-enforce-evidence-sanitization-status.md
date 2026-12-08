---
title: 'Enforce accessibility evidence sanitization status (DW-1511)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: 'e5a3614f8c16326fb9884ddd98971816b37707ea'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A pack can claim release readiness while its machine-readable `sanitization_status` contains free-form text such as "pending review". The evidence-pack rules already require a blocked classification until sanitization is documented.

**Approach:** Require one exact `passed`, `pending`, or `failed` status on every pack, and only allow `passed` for a non-blocked classification. Keep manifest review as the source for this declared status rather than claiming the validator can inspect attachments. Align the examples and normalize the historical pack without changing its evidence or blocked classification.

</frozen-after-approval>

## Implementation Notes

The YAML and prose validators added for DW-1512 and DW-1513 now provide the automated check this item was waiting for. The current pack's existing manifest records a manual redaction-review pass for each of its three repository Markdown artifacts. Per-artifact machine-readable status remains separate (DW-1503).

## Verification

- Red: `run-with-temp node --test tests/eng/validate-accessibility-evidence-pack.test.mjs` with Node 26.4.0 reproduced the two unchecked cases, 14 passed and 2 failed.
- Green: the same command passed all 16 tests and the direct `node eng/validate-accessibility-evidence-pack.mjs docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md` check passed.
- `run-with-temp pwsh -NoLogo -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` and scoped `git diff --check` passed.
