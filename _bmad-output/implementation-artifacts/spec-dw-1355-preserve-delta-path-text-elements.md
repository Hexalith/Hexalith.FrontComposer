---
title: 'DW-1355 preserve text elements at schema delta path truncation'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A schema delta path truncated after 256 UTF-16 code units may show only part of a decomposed letter or multi-scalar text element, even though its surrogate pairs are valid.

**Approach:** Back up to the nearest complete text-element boundary when shortening a path. Keep the 256-unit prefix and three-period marker, leave untruncated text unchanged, and preserve malformed-surrogate handling. Do not normalize schema identifiers or change their fingerprint.

</frozen-after-approval>

## Implementation Notes

- Review narrowed the shipped behavior to the ledger's combining-mark case. The bounded check walks backward only when the scalar at the nominal cut is a nonspacing, spacing combining, or enclosing mark. It does not depend on version-specific grapheme segmentation or promise general text-element boundaries. The ASCII path does no category lookup, and the existing malformed-surrogate cleanup still applies.
- The focused public-API theory covers a cut before or between decomposed marks, exact-fit controls, all three mark categories, a supplementary mark, and a supplementary base.
- After the review revision, the Debug SourceTools.Tests build and the Debug Schema netstandard2.0 build both passed with zero warnings and errors.
- The xUnit class prefix `Hexalith.FrontComposer.SourceTools.Tests.Diagnostics.SchemaMigrationDelta*` passed all 46 tests, including the nine new cases.

## Review Triage Log

- Medium, fixed: replaced host-dependent grapheme segmentation with a combining-category boundary check scoped to the reported failure.
- Medium, fixed: no general Indic conjunct or flag segmentation promise remains in the public contract.
- Low, fixed: removed the malformed-input/CRLF segmentation layer, retaining the existing malformed-surrogate cleanup and bounds.
