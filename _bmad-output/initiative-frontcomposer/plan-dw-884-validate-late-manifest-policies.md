---
title: 'DW-884 Validate authorization catalog for late registrations'
type: bugfix
ticket: ''
created: '2026-12-15'
status: built
baseline_revision: '8ac2fb1cbe14c1c7a9abee220c15f3db149be073'
route: full
route_source: pinned
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [CONTRIBUTING.md, .editorconfig, .gitattributes, Directory.Build.props, references/Hexalith.AI.Tools/hexalith-llm-instructions.md]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

The built-in Shell registry accepts manifests after the authorization catalog validator runs. Apply the same established catalog and strictness to those registrations so late mutations cannot bypass the validation chosen by the adopter. Prove through the normal hosted validator and registry that a rejected late registration never becomes discoverable.

## Boundaries & Constraints

**Always.** Use the frozen startup catalog and its existing option behavior. When startup would accept an empty catalog with a count-only warning, use that same rule at runtime. Reject a late catalog violation before publication when existing strict mode would reject it at startup. In non-strict mode keep the existing warning semantics. Preserve command ownership checks, case-sensitive policy matching, navigation, and registration merges. Do not invoke application logging or arbitrary callbacks under the registry lock. Runtime authorization evaluation and custom registry registration contracts stay unchanged.

## I/O & Edge-Case Matrix

| Scenario | Input | Expected behavior |
| --- | --- | --- |
| Strict late rejection | A hosted registry receives a manifest introducing an unlisted policy | RegisterDomain rejects it and the registry retains its prior snapshot. |
| Ordinary valid registration | Introduces only policies present in the frozen catalog | Registry publishes the complete manifest or merge. |
| Advisory catalog | A non-strict catalog misses an entry, or the catalog is empty | Same count-only warning rules as startup and the valid manifest becomes visible. |
| Initial registration | Manifest present at startup | Existing aggregation and validation result. |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Services/Authorization/FrontComposerAuthorizationPolicyCatalogValidator.cs` has the existing single-start check and privacy contract. Extract the common pure catalog classification and reuse its established result reporting.
- `src/Hexalith.FrontComposer.Shell/Registration/FrontComposerRegistry.cs` owns startup collection and late add/merge under `_sync`. Enable the frozen catalog check with the initial registry validation so a concurrent registration cannot pass between the two. Check only a valid candidate and reject before changing `_manifests`. Emit any advisory after leaving the lock.
- `src/Hexalith.FrontComposer.Shell/Options/FrontComposerAuthorizationOptions.cs` documents and captures the existing validation decision. Clarify its effect for late built-in registrations.
- Existing Shell authorization catalog validator and registry tests exercise hosted validation, frozen options, startup diagnostics, and registry merge behavior. Use these surfaces for late-registration regression coverage.

## Tasks & Acceptance

- [x] Enforce the existing catalog admission result on non-startup publication using the same immutable settings and policy normalization.
- [x] Test strict rejection and atomicity, successful runtime add/merge, redacted advisory behavior, and unchanged startup checks.

## Implementation Notes

The parent handles ledger status, CA1707 test identifiers, and the scoped commit. Keep Git and other tracked changes untouched. Use `run-with-temp` for focused builds and tests. The parent completed an isolated baseline Aspire check. Preserve any concurrent edit outside this item. Reference material on ASP.NET Core named policies is at https://learn.microsoft.com/aspnet/core/security/authorization/policies?view=aspnetcore-11.0. This item checks the configured FrontComposer catalog without querying or replacing the ASP.NET Core policy provider.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Low | Leave existing contract | The registry already cloned derived manifest records under its lock before this change. The new catalog classification operates on the validated candidate and adds no adopter callback under the lock. Replacing the existing record copy would change the registration contract. |
| Medium | Patch | The first successful validation pins the catalog. A separately constructed validator cannot replace it, as covered by the repeat-activation regression. |
| Medium | Patch | A nonfatal logger failure after publication no longer fails the caller or prevents another queued diagnostic. The throwing-logger regression verifies accepted registration and continued advisory handling. |
| Medium | Patch | The parent reseals the separately staged test declarations. |
| Low | Patch | Modified registration branches use Allman braces and new public test methods have XML summaries. |

The initial focused Release run passed 113 cases. The final targeted Release run passed all 89 catalog, registry, and fatal exception taxonomy cases after the two review fixes. Both builds reported zero warnings and errors.

## Verification

- Build `tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj` in Release. Run the existing authorization catalog, registry, and bootstrap tests with `DiffEngine_Disabled=true`.
- Run the C# test identifier inventory after the parent has staged the intended test changes, if declarations changed.
