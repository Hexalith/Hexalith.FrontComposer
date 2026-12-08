---
title: 'Narrow the CA1707 test naming exception (DW-1766)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '56cb0885e3d23323f51fd2863a83285976faaf9e'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A broad EditorConfig exception disables CA1707 for all C# identifiers under `tests/`, even though the exception only exists to permit underscore-separated xUnit test method names.

**Approach:** Bind the exception to the reported method identifier of an actual xUnit test. Keep all other test identifiers subject to the SDK analyzer, retain the exact Contracts compatibility exemption, and prove both boundaries through compiler specimens already in the governance suite.

</frozen-after-approval>

## Implementation Notes

The SDK CA1707 `api_surface` option selects symbol accessibility, not attributes or declaration kind. The repository-only suppressor recognizes xUnit v3 test methods semantically, through the exact `Xunit.v3.IFactAttribute` symbol, including theories and non-derived custom fact attributes, and matches the reported span against the declared method identifier. Adding only a compiler extension in `tests/Directory.Build.props` keeps it outside production projects and published packages. The two test types previously masked by the blanket exception were renamed. Historical Story 11.5 evidence naming `Story11_5ResolutionTests` points to the same test methods in `Story115ResolutionTests`. Likewise, `Story12_4_RedPhaseDefTests` is now `Story124RedPhaseDefTests`.

The solution, analyzer `.csproj`, and test props are part of the governed consumer configuration. Land the exact after-state using the existing configuration-only `consumer_projection_transition` protocol with separate stage and retirement commits, without folding a policy authorization or unsealed config change into the implementation commit.

## Review Triage Log

- Quick review corrections verified. The compiler specimen uses a scratch copy of the analyzer, recognizes real xUnit custom fact interfaces, and preserves discoverability of the renamed suites.

- Quick review, fixed. Resolve the built analyzer with an evaluation-only property query and copy it into the specimen's disposable directory. Repeated builds no longer reference the live analyzer project.
- Quick review, fixed. Recognize the xUnit v3 fact interface rather than a concrete attribute hierarchy. The compiler specimen now includes a custom fact backed by the standard discoverer, without inheriting `FactAttribute`.
- Quick review, fixed. Added the historical-to-current fixture type names above. Test methods in those fixtures were not renamed.

## Verification

- Release solution and non-incremental Release Shell test project builds passed with zero warnings and errors.
- The scratch-only compiler specimen copied the built analyzer without referencing its live project. Actual xUnit facts, theories, and a custom attribute implementing `IFactAttribute` without inheriting `FactAttribute` compiled, while a test class, field, undiscovered method, and parameter with underscores each raised CA1707. Production and adjacent Contracts paths remained checked, and the exact `FcDiagnosticIds.cs` compatibility exception remained active.
- The governance contract and identifier inventory each passed in an isolated candidate checkout. The baseline count of 3,805 and digest `42a6e7cd2e1b3a56188ad5a14eca1ed7d85c8d46eb90922903f77a0b1f0bf0d7` moved to 3,803 and `856fa7554fb78ca3cdc6f9c7ffe34271d64113f49819a74cb770ccbf5828bb98`. Nineteen method entries were rekeyed for the two file renames, the two non-method entries were removed, and the Contracts seal was unchanged.
- Final integration found and corrected the tracked project inventory check. The SDK 11 inventory includes `TestNamingSuppressor`; the closed legacy Immutable selector cohort remains unchanged. Current catalog acceptance, historical fixture acceptance, and the negative legacy selector widening all passed.
