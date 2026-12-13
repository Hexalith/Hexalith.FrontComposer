---
title: 'Guard pending-command accessible names against missing translations (DW-1208)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: '55f556f7de5d940b85dbde977d220104bccaa202'
route: full
route_source: pinned
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', 'references/Hexalith.AI.Tools/hexalith-llm-instructions.md', '.editorconfig', '.gitattributes', 'Directory.Build.props', 'Directory.Build.targets', 'CONTRIBUTING.md', 'references/Hexalith.AI.Tools/hexalith-ux-instructions.md', '_bmad-output/project-docs/architecture.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Resolve DW-1208 in the active deferred-work ledger.

Add the ledger's deferred test-gate coverage for pending-command indicator accessibility strings. A missing resource key currently becomes exposed as an accessible name when the localizer falls back to the key. Exercise the real compiled English and French resources in the indicator's default branch so removing or blanking the translation fails the default Shell test lane. Preserve the supported override.

## Boundaries & Constraints

Preserve the public API, caller compatibility, runtime limits, and existing repository checks. Keep implementation and focused regression coverage scoped to this item.

</frozen-after-approval>

## Code Map

- `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/Story14ShellStringOwnershipTests.cs` — primary implementation entry and existing culture-scope convention.
- `src/Hexalith.FrontComposer.Shell/Components/DataGrid/FcNewItemIndicator.razor` and its code-behind emit aria-label from NewItemIndicatorAriaLabel, using AriaLabelOverride when present.
- `src/Hexalith.FrontComposer.Shell/Resources/FcShellResources.resx` and `FcShellResources.fr.resx` are the tracked translation sources.
- `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/Story14ShellStringOwnershipTests.cs` exercises localized markup with real StringLocalizer instances. The existing `tests/Hexalith.FrontComposer.Shell.Tests/Components/DataGrid/FcNewItemIndicatorTests.cs` covers the adopter override and should run without edits for this item.

## Tasks & Acceptance

- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/Story14ShellStringOwnershipTests.cs` — implement the scoped behavior and verify adjacent callers.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Components/Layout/Story14ShellStringOwnershipTests.cs` — cover the named fallback risk with real resources and verify an adopter override.
- WHEN plain indicator markup renders in English or French, its accessible name shall be nonempty and localized without exposing the resource key or silently falling back to English in the French case.

## Implementation Notes

Leave Git staging, the ledger closure, and the commit to the coordinating agent. Modify only the product and test files owned by this plan. Keep builds and test runs serialized with `flock artifacts/deferred-seven-20261213/dotnet.lock` and use `run-with-temp` for disposable jobs. Save the build and test output under `artifacts/deferred-seven-20261213/` with the item ID in the filename. Notify the coordinator before building so it can confirm the baseline job has finished. Report blockers with the command and actual result.

## Plan Change Log

## Review Triage Log

The Release build had zero warnings and errors, and all 33 focused tests passed. Removing only the French key in an isolated resource build produced one expected French failure while the English case passed. Peer review found no issues.

## Verification

Run the indicator tests and the localized shell ownership tests in Release. If feasible, prove the check fails when the relevant resource entry is absent in an isolated checkout.
