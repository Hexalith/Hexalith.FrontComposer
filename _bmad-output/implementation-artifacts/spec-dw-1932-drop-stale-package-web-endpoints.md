---
title: 'Drop stale published FrontComposer web endpoints'
type: 'bugfix'
created: '2026-12-02'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Route-shaped StaticWebAssetEndpoint items can retain a published FrontComposer asset when a source asset supplies the same route. NuGet puts the physical file on AssetFile, while the route is the item identity.

**Approach:** Use the packaged asset provenance to remove stale endpoints while preserving the same-route source endpoint and unrelated endpoints. Keep the existing source/package selection policy unchanged.

</frozen-after-approval>

## Implementation Notes

- Route-shaped endpoint identities carry no package ID in the generated NuGet props. Their physical file is on `AssetFile`, and the sibling asset records `SourceType=Package` and the package `SourceId`. Match explicitly identified FrontComposer package assets to endpoints by normalized physical path, never by route. Preserve the exact package-family boundary on both asset and endpoint metadata.
- Route package cleanup through the existing shared target so the UI project cannot discard package asset metadata before the join. Keep its separate standalone UI root asset removal and package selection unchanged.
- The MSBuild regression covers same-route source endpoint variants, Windows-style path normalization, a numbered route and year-named source checkout, and a similarly named but unrelated package. A separate disposable probe imported both real FrontComposer Shell 5.0.0 NuGet props and kept only the matching source endpoint.
- A fresh serialized Debug AppHost build with disposable outputs passed with zero warnings and errors. Its active UI manifest retained 34 Shell assets, none packaged. Both endpoint variants of the density CSS route pointed to source assets (plain and gzip).

## Review Triage Log

- Medium, patched. Identifies published assets by scoped package metadata and matches endpoint AssetFile, preserving numeric routes, year-named source checkouts and similarly named packages.
- Medium, verified. The actual Debug AppHost build produced the UI manifest with no packaged Shell assets and source-backed plain and gzip endpoints for the shared route.
