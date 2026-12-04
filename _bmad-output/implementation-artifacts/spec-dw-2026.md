---
title: 'DW-2026 Localize the route authorization status'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Pending authorization on protected routes displays an English-only live status, even when the FrontComposer UI host uses French.

**Approach:** Render the authorization message from the same Shell localizer as the forbidden route. Preserve the existing neutral English wording, the polite status and its route-focus marker, and provide French copy. Verify the actual router renders the localized status while authorization is pending and removes it when authorization completes.

</frozen-after-approval>

## Implementation Notes

- `Routes.razor` uses its existing Shell localizer and a route-specific `RouteAuthorizingStatus` resource in neutral English and French. The existing `role`, `aria-live` and route marker are unchanged.
- The mounted `ProductionRouterTests` regression exercises the pending and denied phases in English and French. It failed only in French before the change. The full UI test assembly passed all 31 tests after the change.
- The default Debug test-project restore is blocked by the Parties `NU1109` downgrade. The isolated invocation with `-p:HexalithMcpCliVersion=5.0.3` (the workspace Builds catalog selection) built the actual host and tests with zero warnings or errors without changing any pin.
- Applied the review follow-up to the adopter router example in `docs/reference/components/front-composer-shell.md` and to its production-router integration theory. The four cases verify English and French through both allowed and denied outcomes, and check that the pending marker is absent after completion.
- Default restore blocker: `run-with-temp flock artifacts/deferred-followthrough-20261204/dotnet.lock dotnet build tests/Hexalith.FrontComposer.UI.Tests/Hexalith.FrontComposer.UI.Tests.csproj -c Debug -m:1` failed with `NU1109` in Parties.
- Red regression against the original router: `dotnet build tests/Hexalith.FrontComposer.UI.Tests/Hexalith.FrontComposer.UI.Tests.csproj -c Debug -m:1 -p:HexalithMcpCliVersion=5.0.3`, then `dotnet tests/Hexalith.FrontComposer.UI.Tests/bin/Debug/net11.0/Hexalith.FrontComposer.UI.Tests.dll -method "Hexalith.FrontComposer.UI.Tests.ProductionRouterTests.ProtectedRouteAnnouncesPendingAuthorizationInTheHostCulture"`. The French case got the English literal and failed as expected.
- Reviewed verification: the same catalog-aligned Debug build succeeded with no warnings or errors, and `dotnet tests/Hexalith.FrontComposer.UI.Tests/bin/Debug/net11.0/Hexalith.FrontComposer.UI.Tests.dll` passed all 33 tests. `dotnet tests/Hexalith.FrontComposer.SourceTools.Tests/bin/Release/net11.0/Hexalith.FrontComposer.SourceTools.Tests.dll -class Hexalith.FrontComposer.SourceTools.Tests.Docs.FcDocComponentDocumentationContractTests` passed all 91 cases against the current docs. Verification commands ran inside `run-with-temp` and the shared build lock.

## Review Triage Log

- Low, patched: The adopter-facing router example now renders the same localized resource as the production router.
- Low, patched: The mounted regression proves the pending marker is removed for allowed and denied outcomes in both cultures.
- Low, patched: Exact baseline, red control, build, and test commands are recorded above.
