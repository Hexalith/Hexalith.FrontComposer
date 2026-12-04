---
title: 'Document the adopter SourceTools reference in Counter.Web (DW-1289)'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** An adopter copying Counter.Web can mistake the in-repository SourceTools analyzer project reference for the way to install the published analyzer.

**Approach:** Explain the source-only sample wiring beside the reference and in the sample README. Show the private NuGet package reference, which projects need it, and where to configure its version. Preserve the sample build graph.

</frozen-after-approval>

## Implementation Notes

- Updated the sample README and the comment on the web project's source analyzer reference. The README explains that every project that declares markers must configure the analyzer locally and links the full published-package tutorial.
- A local XML and link check confirmed that the private `PackageReference` matches the adopter tutorial, that the central version and inline version instructions agree, that the relative path and anchor resolve, and that parsed `Counter.Web.csproj` is identical to its baseline when comments are ignored.

## Review Triage Log

- Medium, patched. The original wording omitted separate Razor class libraries. The README now uses `Counter.Specimens` as a concrete example and covers every compilation that declares markers.
- Medium, patched. A versionless `PackageReference` was easy to copy without a version. The revised examples label central package management, show the matching `PackageVersion` entry, and explain the inline alternative.
