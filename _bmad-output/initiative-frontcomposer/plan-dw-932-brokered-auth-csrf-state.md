---
title: 'Propagate explicit anti-CSRF state for brokered authentication challenges (DW-932)'
type: bugfix
ticket: ''
created: '2026-12-13'
status: built
baseline_revision: '32edd7ecfd80a47a78e3a1c0ecae71c1c626e112'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/initiative-frontcomposer/deferred-work.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `FrontComposerAuthRedirector.RedirectAsync` in `src/Hexalith.FrontComposer.Shell/Services/Auth/FrontComposerAuthRedirector.cs` (and the mapped `/authentication/challenge` endpoint in `src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerAuthenticationServiceExtensions.cs`) issued `HttpContext.ChallengeAsync` with only `AuthenticationProperties.RedirectUri` populated. While ASP.NET Core's OIDC and OAuth handlers manage their own protocol `state`/`nonce` values, adopter-supplied SAML2 (`Saml2.Enabled`) and custom-brokered (`CustomBrokered.Enabled`) handlers had no framework-supplied explicit anti-CSRF state token propagated in `AuthenticationProperties.Items` (DW-932).

**Approach:** Add a documented public item-key constant `FrontComposerAuthRedirector.BrokeredCsrfStateItemKey` (`".Hexalith.FrontComposer.BrokeredCsrfState"`) and a stateless, allocation-minimal challenge-properties factory (`CreateChallengeProperties`) that preserves `FrontComposerReturnUrl.Sanitize` and populates a fresh 256-bit cryptographically random URL-safe base64url token (`RandomNumberGenerator.Fill` + `Base64Url.EncodeToString`) under `BrokeredCsrfStateItemKey` whenever `SelectedProviderKind` is `Saml2` or `CustomBrokered`. Leave `OpenIdConnect`, `GitHubOAuth`, and `None` untouched so handler-managed state/nonce flows receive no spurious items. Reuse `CreateChallengeProperties` from `MapHexalithFrontComposerAuthenticationEndpoints`, update `docs/validation/api-summary-baseline.txt` for the newly documented `FrontComposerAuthRedirector` type, and add comprehensive unit tests in `FrontComposerAuthRedirectorTests` and `FrontComposerAuthenticationServiceExtensionsTests`.

</frozen-after-approval>

## Implementation Notes

- Updated `src/Hexalith.FrontComposer.Shell/Services/Auth/FrontComposerAuthRedirector.cs`:
  - Added XML documentation on `FrontComposerAuthRedirector`, `BrokeredCsrfStateItemKey`, `RedirectAsync`, and `CreateChallengeProperties`, and normalized formatting to Allman braces.
  - Added `public const string BrokeredCsrfStateItemKey = ".Hexalith.FrontComposer.BrokeredCsrfState"`.
  - Added `internal static AuthenticationProperties CreateChallengeProperties(FrontComposerAuthenticationOptions options, string? returnUrl)` which validates `options`, sanitizes `returnUrl` via `FrontComposerReturnUrl.Sanitize`, and populates `properties.Items[BrokeredCsrfStateItemKey]` with 32 bytes from `RandomNumberGenerator.Fill` encoded via `Base64Url.EncodeToString` (43 URL-safe base64url characters, no padding) when `options.SelectedProviderKind is FrontComposerAuthenticationProviderKind.Saml2 or FrontComposerAuthenticationProviderKind.CustomBrokered`.
  - Kept `FrontComposerAuthRedirector` completely stateless (no per-user or cached token fields) and kept the public constructor signature unchanged for `6.3.0` package-validation compatibility.
- Updated `src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerAuthenticationServiceExtensions.cs`:
  - Delegated `/authentication/challenge` `AuthenticationProperties` creation in `MapHexalithFrontComposerAuthenticationEndpoints` to `FrontComposerAuthRedirector.CreateChallengeProperties(options, returnUrl)` so cookie-middleware challenge redirects and `IAuthRedirector.RedirectAsync` share identical return-URL sanitization and brokered CSRF state behavior.
- Updated `docs/validation/api-summary-baseline.txt`:
  - Removed the now-resolved `Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerAuthRedirector` entry now that `FrontComposerAuthRedirector` has an XML `<summary>`.
- Updated `tests/Hexalith.FrontComposer.Shell.Tests/Services/Auth/FrontComposerAuthRedirectorTests.cs`:
  - Extended `FakeAuthenticationService` to capture `AuthenticationProperties` alongside scheme and `RedirectUri`.
  - Added 7 PascalCase test methods (9 test cases) verifying SAML2 and CustomBrokered 256-bit base64url CSRF state propagation, per-invocation token uniqueness across 16 consecutive redirects per brokered provider, omission of `BrokeredCsrfStateItemKey` for OIDC, GitHub OAuth, and `None`, and unsafe return-URL sanitization alongside CSRF state generation.
- Updated `tests/Hexalith.FrontComposer.Shell.Tests/Extensions/FrontComposerAuthenticationServiceExtensionsTests.cs`:
  - Extended `RecordingAuthenticationService` to capture `ChallengeAsync` calls and added `MapAuthenticationEndpointsChallengePopulatesBrokeredCsrfStateForSaml2AndOmitsForOidcAsync` verifying the mapped `/authentication/challenge` endpoint matches `FrontComposerAuthRedirector` behavior.

## Plan Change Log

- None.

## Review Triage Log

- Self-review verified five critical edges before committing:
  1. Checking `options.SelectedProviderKind is FrontComposerAuthenticationProviderKind.Saml2 or FrontComposerAuthenticationProviderKind.CustomBrokered` aligns strictly with `options.SelectedChallengeScheme()`, preventing mismatched state propagation if unvalidated options ever toggle multiple provider flags.
  2. Avoiding setting `AuthenticationProperties.IssuedUtc` on challenge properties prevents overwriting or skewing ticket issuance timestamps if a brokered handler round-trips challenge properties into `SignInAsync`.
  3. Keeping the `FrontComposerAuthRedirector` primary constructor signature unchanged preserved full binary compatibility against `PackageValidationBaselineVersion=6.3.0` (`dotnet pack` succeeded with 0 warnings).
  4. Dropping `Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerAuthRedirector` from `docs/validation/api-summary-baseline.txt` kept DocFX API summary baseline validation clean for `FrontComposerAuthRedirector`.
  5. All new test methods use PascalCase with no underscores and `Async` suffixes, keeping the CA1707 identifier inventory seal (`3807` / `ad2f4f0d...`) unchanged without modifying `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json`.

## Verification

- `dotnet build src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release --no-restore`: `0 Warning(s), 0 Error(s)`.
- `dotnet pack src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -c Release --no-build -o /tmp/dw932-pack`: succeeded (PackageValidation baseline `6.3.0` passed).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Services.Auth.FrontComposerAuthRedirectorTests`: `51/51` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Extensions.FrontComposerAuthenticationServiceExtensionsTests`: `17/17` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -namespace Hexalith.FrontComposer.Shell.Tests.Services.Auth`: `148/148` passed (`0` errors, `0` failed, `0` skipped).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -method "*AnalyzerPolicy_IdentifierInventory_MatchesSeal"`: `1/1` passed.
- `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .`: `testPublicDeclarationIdentifiers=3807`, `testInventorySha256=ad2f4f0d648173f17a5a5d9eaecb8204495e89e6ab3d0d316222197ae67ca8fc`, `contractsPublicDeclarationIdentifiers=90`, `contractsInventorySha256=f34cb1763f2e1c5439c154972a5c428150a4e0325413e56d59be152b9699beb2` (matches `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` unchanged).
- `pwsh ./eng/validate-docs.ps1 -SkipSnippetBuild`: verified `Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerAuthRedirector` has zero API-summary baseline issues (only two pre-existing unrelated UIDs reported: `SchemaDelta`, `FrontComposerMcpRuntimeManifestAggregator`).
