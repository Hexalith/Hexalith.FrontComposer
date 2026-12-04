---
title: 'Document projection seed scope for Testing adopters'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A bUnit test that dispatches a generated projection-loaded action directly can seed Fluxor while still displaying an empty view, because the view cannot associate unstamped data with the active tenant and user. This requirement was missing from the Testing package README and from the composition example in the published how-to.

**Approach:** Document the two scope fields and show the Testing host composition pattern using `host.UserContext`. Distinguish an initial direct seed from request-correlated results after the first request or a scope change. Keep the Testing package and generated runtime behavior unchanged.

</frozen-after-approval>

## Implementation Notes

- The package README explains the two scope fields and links to the how-to's runnable Counter composition example. The example initializes Fluxor, registers the generated domain, seeds a synthetic row with host scope IDs, and asserts that the row reaches a real grid cell.
- The guide preserves the inherited-host context resolver and distinguishes direct initial seeding from results correlated with a request. Post-switch IDs come from the active context, while the generation comes from the current projection state.
- Validation from the repository root: `run-with-temp pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` validates documentation source. `run-with-temp dotnet tests/Hexalith.FrontComposer.Testing.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Testing.Tests.dll -method '*CounterProjectionView_WithCompositionHost_RendersDataGridAndViewOverride'` passed the existing composition test with the Release assemblies.
- A disposable compiler/renderer probe extracted the exact documented snippet from Markdown. The stamped example passed against the built Counter and Testing assemblies, while removing either field independently prevented the grid from rendering. Logs and probe are under `artifacts/deferred-batch-20261204-next/`.
- After review, both documents distinguish the default host accessor from DI replacements, manual `ScopeChangedAction` dispatch from application-owned reset, and captured request provenance from mutable scope when a result arrives. The sample method follows PascalCase. Reviewed evidence is in `DW-2016-reviewed-docs-validation.log` and `DW-2016-reviewed-exact-snippet.log`.

## Review Triage Log

- Patched: The default builder context and custom DI accessors are documented separately.
- Patched: Manual identity-property changes require an explicit scope reset unless the application owns it.
- Patched: Results reuse the captured request correlation, IDs, and generation rather than reading a changed scope.
