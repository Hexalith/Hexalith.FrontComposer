---
title: "DW-1512 check accessibility evidence pack final classification"
type: bugfix
ticket: ""
created: "2026-12-08"
status: built
baseline_revision: "bda1fcff09d687e36bcdacf4ce4d556fdf23351a"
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

**Problem:** A release evidence pack can state one final status in its prose and a conflicting status in its machine-readable classification.

**Approach:** Extend the local validator to require one explicit status in the canonical final-classification section and check it against the validated YAML. Ignore commented-out and example text. Do not infer the meaning of narrative prose or whether a release is authorized.

</frozen-after-approval>

## Implementation Notes

The Markdown is lexed once. The existing top-level section helper selects the
canonical Final Release Classification section, where one standalone declaration
must give a recognized inline-code status. Comments, fenced examples, and other
sections do not supply a declaration. Missing, malformed, duplicate, or conflicting
declarations fail the same local CLI without changing the pack's evidence or status.

## Plan Change Log

## Review Triage Log

- Medium, patched. Inline comments can split the rendered status label into
  multiple text tokens. The parser now joins adjacent visible text after
  dropping comments, so a comment-split conflicting declaration still fails.
- Low, patched. Classification label wording inside ordinary prose is not a
  declaration. Candidate detection now looks only at leading visible tokens.
- Medium, patched. A paragraph under an example subsection cannot supply the
  parent section's declaration. The parser reads only the section's direct
  paragraphs before its first nested heading.

## Verification

- `node --test tests/eng/validate-accessibility-evidence-pack.test.mjs` under `run-with-temp` using Node 24.22.1 — 14 passed, 0 failed or skipped.
- `node eng/validate-accessibility-evidence-pack.mjs docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md` — exit 0.
- `pwsh -NoLogo -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` — passed the documentation validation checks.
- Scoped `git diff --check` passed.
