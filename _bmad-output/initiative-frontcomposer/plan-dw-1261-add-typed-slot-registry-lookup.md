---
title: 'DW-1261 Add typed slot registry lookup'
type: feature
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '4967bc3c2e2fa06bd83ea79c99956ec6c13caaa5'
route: full
route_source: pinned
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent">

## Intent

Adopter code can accidentally pass an incorrect field-name string to the runtime registry. Add an expression-based lookup that follows the same typed property-selection rules as registration and delegates to the existing registry.

## Boundaries & Constraints

Keep this change in its owning repository. Preserve published compatibility and the repository's verification gates within the scope of the intended behavior. Close only this deferred item in its implementation commit.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Contracts/Rendering/IProjectionSlotRegistry.cs` — Expose a discoverable extension method in Contracts.Rendering without adding a member to the registry interface.
- `src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionSlotSelector.cs` — Reuse the typed selector for canonical property identity and existing error behavior.
- `tests/Hexalith.FrontComposer.Shell.Tests/Services/ProjectionSlots/ProjectionSlotRegistryTests.cs` — Exercise valid, invalid and ambiguous lookups, and existing role fallback.
- `docs/reference/components/customization.md` — Document the opt-in lookup for hand-authored callers.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Contracts/Rendering/IProjectionSlotRegistry.cs` — Expose a discoverable extension method in Contracts.Rendering without adding a member to the registry interface.
- [x] `src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionSlotSelector.cs` — Reuse the typed selector for canonical property identity and existing error behavior.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Services/ProjectionSlots/ProjectionSlotRegistryTests.cs` — Exercise valid, invalid and ambiguous lookups, and existing role fallback.
- [x] `docs/reference/components/customization.md` — Document the opt-in lookup for hand-authored callers.

When an adopter passes a supported property expression, typed lookup shall match the corresponding string lookup for exact, fallback and suppressed registrations. An invalid expression shall fail the same selector validation as typed registration.

## Implementation Notes

- `ProjectionSlotRegistryExtensions.Resolve<TProjection, TField>(field, role)` is discoverable in
  `Contracts.Rendering` and linked from the registry interface documentation. It follows
  `AddSlotOverride` argument order and accepts a typed lambda or expression. The extension
  validates the expression through `ProjectionSlotSelector.Parse` and passes the projection type,
  role, and canonical name to the existing registry.
- The registry tests exercise expression and string lookup together for exact matches,
  role-agnostic fallback, missing fields, case sensitivity, and suppressed registrations. A
  nested expression checks the exception message, parameter name, and help link against
  typed registration. The fallback test also exercises a boxed value-type selector.
- The CA1707 comparison with `4967bc3c2e2fa06bd83ea79c99956ec6c13caaa5` found one added
  declaration, `Resolve_InvalidSelector_ThrowsSameValidationAsRegistration`, and updated
  the test seal to 3,792 declarations. The Contracts seal contains 93 declarations.

## Plan Change Log

## Review Triage Log

- Low, patched. Verification now builds the owning-checkout Shell test assembly before invoking the CA1707 seal test and records a passing run.
- Low, patched. The HFC1038 help page identifies both typed lookup and registration and directs readers to correct the failing selector. DocFX passed again.

## Implementation handoff

- Read the DW-1261 entry in `_bmad-output/initiative-frontcomposer/deferred-work.md` before editing.
- Read the applicable repository instructions and the Hexalith baseline. The existing untracked plans
  for other deferred items belong to the batch. Work only on this item and this plan.
- Use `run-with-temp` for disposable job workspaces, keep test evidence in
  `artifacts/deferred-seven-20261214/`, and record exact commands and pass/fail counts here.
- If test declarations are added or renamed, follow the repository identifier-inventory reseal
  procedure. Stage only owned new test paths where required for inventory discovery. The parent
  handles the commit.
- After verification, mark only this item done in the ledger with a factual resolution. Check off
  completed tasks and add implementation notes. Report any blocker before closing the ledger.

- Run DocFX from the owning Git checkout via `run-with-temp pwsh ./eng/validate-docs.ps1`.
  This allows the validator to read the selected Builds catalog from its Git object. Use the
  focused test classes listed below.

- The batch Aspire baseline already started the AppHost and recorded Counter Web healthy in
  `artifacts/deferred-seven-20261214/aspire-resources.json`. Use the focused checks for this item;
  the parent runs the default solution test lane after all item commits.

- Run the focused Release build and test assemblies from the owning Git checkout, using
  `run-with-temp` for their scratch. Use a disposable clean checkout for identifier comparison
  if required. Shared default Release verification is the parent's batch check.

## Verification

Build Contracts for both target frameworks. Build and run the focused slot registry tests, validate docs and reseal the test identifier inventory.

Run the Release builds and focused xUnit classes from the owning checkout using the same
disposable artifacts path. The CA1707 seal check builds the test assembly into the owning
checkout so the test can locate the solution and read the tracked source files. The
`dw-1261-*` logs are in `artifacts/deferred-seven-20261214/`.

```bash
run-with-temp bash -c 'set -euo pipefail
dotnet build src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj --configuration Release --artifacts-path "$TMPDIR/build" -m:2 --nologo --disable-build-servers
dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --artifacts-path "$TMPDIR/build" -m:2 --nologo --disable-build-servers
DiffEngine_Disabled=true dotnet "$TMPDIR/build/bin/Hexalith.FrontComposer.Shell.Tests/release/Hexalith.FrontComposer.Shell.Tests.dll" -class "Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots.ProjectionSlotRegistry*" -class Hexalith.FrontComposer.Shell.Tests.Extensions.ProjectionSlotServiceCollectionExtensionsTests'
run-with-temp pwsh ./eng/validate-docs.ps1
run-with-temp bash -c 'set -euo pipefail
git clone --quiet --shared --no-checkout . "$TMPDIR/baseline"
git -C "$TMPDIR/baseline" checkout --quiet --detach 4967bc3c2e2fa06bd83ea79c99956ec6c13caaa5
dotnet run --project eng/analyzer-identifier-inventory -c Release --artifacts-path "$TMPDIR/inventory" --disable-build-servers -- . --compare "$TMPDIR/baseline"'
run-with-temp bash -c 'set -euo pipefail
dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release -m:2 --nologo --disable-build-servers
DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.AnalyzerPolicyGovernanceTests.AnalyzerPolicy_IdentifierInventory_MatchesSeal'
run-with-temp bash -c 'dotnet pack src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj --configuration Release --artifacts-path "$TMPDIR/compat" -p:Version=6.4.0 -p:PackageVersion=6.4.0 -p:EnableFrontComposerPackageValidation=true -m:2 --nologo --disable-build-servers'
git diff --check
```

- The Contracts build passed for `net11.0` and `netstandard2.0`. Both Release builds had
  zero warnings and zero errors. The focused run passed 163 tests and the CA1707 seal
  check passed one test, with zero failures or skips.
- DocFX validation passed, including all 11 compiled documentation snippets. Contracts
  package and runtime API compatibility validation passed against published 6.3.0 using
  a local candidate version of 6.4.0. Pack emitted the existing missing-readme advisory.
- The initial Shell build reported CA1859 for a test local typed as the registry
  interface. Keeping that local typed as the concrete registry corrected it. The initial
  package check omitted the version properties and reported CP0003 because the local
  fallback assembly version was 1.0.0.0. The stable candidate version corrected it.
