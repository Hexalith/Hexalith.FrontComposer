---
title: "DW-1513 accessibility evidence pack YAML validation"
type: bugfix
ticket: ""
created: "2026-12-08"
status: built
baseline_revision: "8dd8a072cfa935343b259984638b000855681fe2"
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem:** A release evidence pack can silently carry duplicate YAML keys, malformed YAML, or classification fields with the wrong types.

**Approach:** Add a local validator that parses the authoritative section, checks the documented classification shape for new or updated packs, and fails on invalid input. Document and exercise it against the current pack. It does not interpret prose, attest approval, change release classification, or add a workflow.

</frozen-after-approval>

## Implementation Notes

The validator uses the `marked` and `js-yaml` versions pinned in the existing root npm lockfile. No new dependency or network check is required.
A top-level Markdown heading selects one explicitly closed fenced YAML document.
Strict parsing rejects duplicate or non-string keys at any depth, malformed YAML,
and multiple documents.
The typed contract covers all classification fields, including immutable candidate
identity and the four typed stakeholder entries. The stdout/stderr contract does not
echo YAML content. The committed blocked pack passes unchanged. The two positive
README examples have intentionally fictional all-zero commit placeholders. In the
fixture tests only, a synthetic nonzero SHA replaces each placeholder.

## Plan Change Log

## Review Triage Log

- Medium, patched. Markdown comments could spoof the selected section and Setext
  headings could hide a true section boundary under the hand-rolled scanner.
  `marked` now selects top-level section tokens and fixtures cover both cases.
- Medium, patched. YAML collection keys and aliases could coerce to required
  string keys. The YAML node listener rejects non-string keys, including explicit
  keys followed by comments, before the loader coerces them.
- Medium, patched. The schema now checks the ordered signed reference projection and
  rejects non-blocked statuses with unresolved blockers or required sign-offs pending,
  and `ready` with residual gates. This is a YAML-only consistency check.
- Low, corrected. The plan now distinguishes README placeholders from the synthetic
  nonzero commits in fixture tests and the immutable candidate guard in production.

## Verification

- `node --test tests/eng/validate-accessibility-evidence-pack.test.mjs` under `run-with-temp` using Node 24.22.1 — 11 passed, 0 failed or skipped.
- `node eng/validate-accessibility-evidence-pack.mjs docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md` — exit 0.
- `pwsh -NoLogo -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` — passed the documentation validation checks.
- Scoped `git diff --check` passed.
