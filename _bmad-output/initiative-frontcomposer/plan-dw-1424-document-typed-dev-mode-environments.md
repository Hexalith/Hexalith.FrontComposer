---
title: 'Clarify type-registered Dev Mode host environments (DW-1424)'
type: chore
ticket: ''
created: '2026-12-09'
status: built
baseline_revision: 'e1f3a3ecd86ad21e717e947a8e7206c0f3be48c2'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', 'docs/reference/components/customization.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The earlier Dev Mode environment discovery gap is fixed and covered by type-registered Development and Production cases. Two published migration guides still imply that only instance and factory registrations work, steering WebAssembly or Blazor Auto adopters away from a supported registration.

**Approach:** Document all supported unkeyed registration forms, the need to register an `IHostEnvironment` rather than only an `IWebAssemblyHostEnvironment`, and the continued Development and Debug gates. Keep both migration guides consistent with the customization reference and update the producer fingerprint for the changed migration artifact. Do not change runtime behavior.

</frozen-after-approval>

## Implementation Notes

The parameterless overload walks service descriptors in reverse, accepts only the unkeyed service type `IHostEnvironment`, and resolves implementation-type and factory registrations through a temporary provider. The explicit overload accepts an existing environment object, but the diagnostic panel still looks up `IHostEnvironment` from the host service provider. The type-registered regression supplies a constructor dependency and exercises both Development and Production. Only the migration guide's canonical LF-normalized SHA-256 changes in the producer manifest.

## Verification

- `run-with-temp env DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Debug --no-artifact-post-processing --filter-class '*AddFrontComposerDevModeExtensionsTests'` built and passed 8 tests, with no failures or skips.
- The same focused checks against the existing Release build with `--configuration Release --no-build` passed 7 tests, with no failures or skips.
- `run-with-temp pwsh -NoLogo -NoProfile -File ./eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` passed. The changed text has no new links or code blocks, so this targeted source/producer check is sufficient.
- Checked all five producer hashes against their canonical LF-normalized input and confirmed only the changed migration artifact was resealed. A scoped `git diff --check` passed.

## Plan Change Log

## Review Triage Log

- Fixed the Release documentation test regression discovered by the broad lane. The existing test now pins the supported typed registration, the WebAssembly-only restriction, and the explicit overload requirement in both guides, while retaining the Debug and published Release boundaries. The focused Release guidance test passed (1/1) and the PowerShell docs source gate passed. No guide or producer fingerprint changed in this review patch.

- Independent integration review checked the two guide statements against the current parameterless overload, the named WebAssembly service boundary, the existing explicit overload, and the producer fingerprint.
