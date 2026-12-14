---
title: 'Arm abandonment guard EditContext on first render (DW-1050)'
type: bugfix
ticket: 'DW-1050'
created: '2026-12-14'
status: built
baseline_revision: '7a86f91c847190f212c7d6ddde7d68a8a8443465'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', 'references/Hexalith.AI.Tools/hexalith-llm-instructions.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Deferred-work item `DW-1050` tracks the first-render guard-arm window in `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandRendererEmitter.cs`: on the initial render of a generated FullPage command renderer, `_formEditContext` was `null`, so `FcFormAbandonmentGuard` rendered inert until the child `{Cmd}Form` completed initialization, invoked `OnEditContextReady`, and triggered a second render of the renderer.

**Approach:** Have `CommandRendererEmitter` construct `_formEditContext = new EditContext(_prefilledModel)` synchronously in `OnInitializedAsync()` immediately after assigning `_prefilledModel` and before `await PrefillDerivableFieldsAsync()`, and pass `EditContext = _formEditContext` directly to both `FcFormAbandonmentGuard` and `{Cmd}Form` across all render modes (`Inline` 0-field and 1-field popover, `CompactInline`, `FullPage`) without wiring `OnEditContextReady` on the renderer (eliminating the redundant post-init callback render). Add an optional `[Parameter] public EditContext? EditContext { get; set; }` to `CommandFormEmitter` while keeping `OnEditContextReady` intact for standalone callers, validating `EditContext.Model` type and reference agreement with `InitialValue`, resynchronizing `_model` / `_editContext` / validation stores / numeric-guid text buffers on `OnParametersSet` when a caller supplies a replacement `EditContext`, and clearing validation stores on `Dispose()`.

</frozen-after-approval>

## Code Map & Implementation Notes

- `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandRendererEmitter.cs`:
  - Initializes `_formEditContext = new EditContext(_prefilledModel);` immediately after `_prefilledModel` assignment in `OnInitializedAsync()`, before `await PrefillDerivableFieldsAsync().ConfigureAwait(false)`.
  - Passes `"EditContext", _formEditContext` to `{Cmd}Form` in `Inline` (0-field and 1-field popover), `CompactInline`, and `FullPage` render modes alongside `"InitialValue", _prefilledModel`.
  - Removes the now-unused private `OnFormEditContextReady(EditContext)` handler and `"OnEditContextReady"` attribute from emitted renderers so `CommandForm.OnInitializedAsync()` does not schedule a redundant callback render of the renderer.
- `src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs`:
  - Adds `[Parameter] public EditContext? EditContext { get; set; }` while retaining `[Parameter] public EventCallback<EditContext> OnEditContextReady { get; set; }` for full standalone caller backwards compatibility.
  - Adds `ResolveExternalEditContextModel(EditContext)` (fails closed with `InvalidOperationException` on wrong model type or `InitialValue` reference mismatch) and `AttachEditContext(EditContext)` (detaches previous handler, clears validation stores, creates fresh `_serverValidationMessages` / `_rejectionValidationMessages`, subscribes `OnFieldChanged`, and syncs `IsDirty`).
  - Emits `OnParametersSet()` unconditionally so replacing `EditContext` on an already-mounted form resynchronizes `_model`, `_editContext`, validation stores, numeric/decimal/guid string & parse-error backing fields, `_serverFormLevelErrors`, and `_modelRevision`; updates protected `OnParametersSetAsync()` to compare `InitialValue ?? _model` so `EditContext`-only replacements also refresh presentation authorization.
  - Clears `_serverValidationMessages` and `_rejectionValidationMessages` in `Dispose()` so shared `EditContext` reuse across child remounts never leaks stale validation messages.
- Snapshots & Tests:
  - Updated all 7 `CommandRendererEmitterTests.*.verified.txt` and 4 `CommandFormEmitterTests.*.verified.txt` Verify snapshots.
  - Updated `CommandRendererEmitterTests.cs` (`Renderer_FullPage_EmitsAbandonmentGuardWithCorrelationAndEditContextWiring`, `Renderer_InlineAndCompactInline_DoNotWrapFormsInAbandonmentGuard`) and added `CommandFormEmitterTests.EmitExternalEditContextParameterSupportsFirstRenderOwnershipAndResynchronization`.
  - Added bUnit runtime regressions in `CommandRendererFullPageTests.cs` (`RendererFullPageArmsAbandonmentGuardOnFirstRenderBeforePrefillCompletes`, `RendererFullPageRendersOnceWithArmedEditContextAndNoRedundantCallbackRender`), `AsyncCommandFormValidationTests.cs` (`ExternalEditContextSynchronizesModelResetAndArmsAbandonmentGuard`, `ExternalEditContextRejectsMismatchedModelTypeOrInitialValue`), and `CommandRendererInlineTests.cs` (`RendererOneFieldPopoverReopenKeepsEditContextSynchronizedWithPrefilledModel`).

## Review Triage Log

- Low, fixed during test authoring: initial `CommandRendererFullPageTests` assertion checked bUnit's `cut.RenderCount == 1`, which includes child `OnAfterRender` interactive-ready updates inside `{Cmd}Form`; refined to `ObservedFullPageCommandRenderer` capturing `_formEditContext` inside `BuildRenderTree` so the test directly proves the renderer itself renders once with a non-null `EditContext` on render #1 (even while async `PrefillDerivableFieldsAsync` is still suspended).
- Low, fixed during edit review: deduplicated `RendererOneFieldPopoverReopenKeepsEditContextSynchronizedWithPrefilledModel` in `CommandRendererInlineTests.cs` after an ambiguous edit anchor.
- Hygiene verified: no files in `Parsing/` or `Transforms/` or `mutation-current-identities.json` were modified; no UTF-8 BOMs in emitters, no `Debugger.Launch()`, zero new CA1707 underscore identifiers (`AnalyzerPolicy_IdentifierInventory_MatchesSeal` passed unchanged), and clean `bash eng/check-committed-files.sh --staged`.

## Verification

- Compiler-server reset & Release builds:
  - `dotnet build-server shutdown && dotnet build tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release` — Succeeded (`0 Warning(s)`, `0 Error(s)`).
  - `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release` — Succeeded (`0 Warning(s)`, `0 Error(s)`).
- SourceTools.Tests (Release):
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests.dll -namespace Hexalith.FrontComposer.SourceTools.Tests.Emitters -namespace Hexalith.FrontComposer.SourceTools.Tests.Mutation -namespace Hexalith.FrontComposer.SourceTools.Tests.Integration -trait- "Category=Performance" -trait- "Category=GovernanceBuild"` — `Total: 761, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests.dll -namespace Hexalith.FrontComposer.SourceTools.Tests.Mutation` — `Total: 226, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests.dll -class Hexalith.FrontComposer.SourceTools.Tests.IdeParity.IdeParityMatrixContractTests` — `Total: 4, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
- Shell.Tests (Release):
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -trait- "Category=GovernanceBuild" -class Hexalith.FrontComposer.Shell.Tests.Generated.CommandRendererFullPageTests -class Hexalith.FrontComposer.Shell.Tests.Generated.CommandRendererInlineTests -class Hexalith.FrontComposer.Shell.Tests.Generated.CommandRendererCompactInlineTests -class Hexalith.FrontComposer.Shell.Tests.Generated.CommandRendererWrapperIntegrationTests -class Hexalith.FrontComposer.Shell.Tests.Generated.DestructiveCommandRendererIntegrationTests -class Hexalith.FrontComposer.Shell.Tests.Generated.AsyncCommandFormValidationTests -class Hexalith.FrontComposer.Shell.Tests.Generated.CommandFormAsyncValidationTests -class Hexalith.FrontComposer.Shell.Tests.Components.Forms.FcFormAbandonmentGuardTests -class Hexalith.FrontComposer.Shell.Tests.Components.Lifecycle.FcLifecycleRestartTests -class Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests` — `Total: 275, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
  - `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal` — `Total: 1, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0`.
