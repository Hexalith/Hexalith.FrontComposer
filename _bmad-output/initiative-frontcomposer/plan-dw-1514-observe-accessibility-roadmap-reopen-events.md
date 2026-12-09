---
title: 'Make accessibility roadmap reopen events observable (DW-1514)'
type: chore
ticket: ''
created: '2026-12-09'
status: built
baseline_revision: 'e7e8f5fa5351e535faec524b398fa915ba039a61'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', 'docs/accessibility-verification/manual-log-template.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The accessibility evidence pack names broad roadmap triggers, but a maintainer cannot tell which observable events warrant review or what to record.

**Approach:** Define one candidate-refresh check that matches concrete, evidence-backed conditions for the six roadmap rows. Link both table representations of each row to that check without changing the historical classification, approvals, or release requirements.

**Success signal:** A maintainer can distinguish a documented trigger from an unchanged or unevaluated row, file the evidence for the named owner, and leave the historical pack's evidence and decisions intact.

</frozen-after-approval>

## Implementation Notes

This documentation-only route keeps trigger review human-run because a local schema validator cannot establish unpublished policy decisions or adopter requirements.

## Verification

- `run-with-temp node eng/validate-accessibility-evidence-pack.mjs docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md` passed the current pack and preserved its blocked classification.
- `run-with-temp node --test tests/eng/validate-accessibility-evidence-pack.test.mjs` passed 16 tests, zero failures or skips.
- `run-with-temp pwsh -NoLogo -NoProfile -File ./eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` passed the documentation source lane. The edited evidence files are outside the DocFX publication globs and introduce no snippets that require compilation.
- A local scope/link check compared the pack with its prior Git version. Exactly the 12 trigger cells changed (two per roadmap ID), plus the shared relative link definition. The anchor resolves and classification, evidence, and approvals are unchanged. Scoped `git diff --check` passed.

## Review Triage Log

- Fixed independent review findings. The candidate comparison covers shared test inputs and specimen implementations. An empty diff is not proof that no rerun is needed, and only failed reflow qualifies as a defect trigger. Candidate path coverage, unchanged historical pack, the Node evidence-pack validator, and PowerShell docs source validation passed.

- Independent integration review verified the six linked conditions and that the workflow distinguishes a trigger from a classification change or approval.
