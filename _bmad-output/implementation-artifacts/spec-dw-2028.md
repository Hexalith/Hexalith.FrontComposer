---
title: 'DW-2028 Reject negative counts from direct grid page loads'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The direct effect does not validate the provider total before classifying a result. Fresh results with negative totals fail indirectly via success-action argument validation, but a not-modified result can falsely revalidate a cached page. The fallback scheduler rejects the malformed count before either classification.

**Approach:** After checking request origin, reject a negative total through the existing safe, localized page failure and completion path. Preserve the last accepted rows and count, valid zero and positive results, and valid cached not-modified responses.

</frozen-after-approval>

## Implementation Notes

- Add a regression to `LoadPageEffectIntegrationTests.cs` that runs the actual terminal reducers, confirms a negative count never displaces the prior accepted page, and checks that the original completion settles with localized failure copy.
- Validate `ProjectionPageResult.TotalCount` in the direct effect before choosing fresh success or not-modified dispatch. Preserve the existing request, generation, completion, and page-size metadata. No changes to the scheduler or public API.

- The existing success-action constructor already rejects a negative fresh count and sends it through the effect's generic failure catch. The red control ran five rows with the unchanged production effect and confirmed that just the cached negative case still falsely succeeded. The fix adds a direct count check after the post-read scope fence and before both dispatch branches, sharing the existing localized failure dispatch with the exception and defensive-finally cases.
- The regression runs actual page reducers, seeded with an earlier successful read, and verifies that the waiting completion settles with support-safe copy while the accepted rows and count stay intact. The same theory confirms fresh zero and valid cached results still succeed.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Debug -m:1` passed with zero warnings and errors before and after the fix. The direct red assembly runner used `-method "*DirectPageLoadRejectsNegativeTotalsWithoutReplacingAcceptedState"` and failed only the negative cached result. The final Debug test assembly passed all 140 tests with `-class "*.State.DataGridNavigation.*" -class "*ShellLayeringTests"`.

- Independent review confirmed in a real mounted .NET 11 `Virtualize<T>` renderer that an ordinary page-failure completion would surface as an unhandled rendering exception on the new cached-invalid path. The effect now marks malformed responses internally and uses an `InvalidDataException` completion only for that condition. Generated code catches it around the completion await, leaves generic failures alone, and returns only the previous cached page with a verified tenant, user, producer scope, and request generation. Cached fallback does not advance successful-read counters or dismiss fresh-row indicators. Normal localized failure and Retry remain active.
- Regression controls cover a nonzero offset, cap-clamped read with unmodified retry size, successful-read sequence and stale-state preservation, scope change during a paused malformed read, and a mounted user switch before the page-state generation resets. The mounted Fluent provider retains the last valid rows for the original user, exposes French failure and Retry, then recovers through the real reducers. The same provider returns no previous-user rows during the before-reset window.
- Malformed direct responses emit warning 5785 with only a pseudonymized view key. The stale-scope result emits no warning. The logger contract is pinned alongside the current hot-path event manifest.
- The reviewed Debug Shell build passed with zero warnings and errors, and its assembly passed 209 selected data-grid, mounted projection, layering and hot-path telemetry tests. The Debug SourceTools build passed with zero warnings and errors. Its 121 selected Razor emitter and role approval cases passed after approving the 12 exact output updates, each limited to the changed page-provider method and its helper.

## Review Triage Log

- High, patched: A dedicated malformed completion is handled at the generated provider boundary. The mounted Fluent grid keeps the last valid rows, shows localized Retry and recovers without an unhandled renderer exception.
- Low, patched: Invalid counts emit a dedicated warning with only a pseudonymized view key.
- Medium, patched: A malformed result received after a scope switch settles as cancellation and does not emit a current-scope warning.
- Low, patched: The nonzero offset and original requested size survive clamping and populate the retry result.
- Medium, patched: The failed cached response does not clear stale state or advance successful-read sequence. A valid cached response still does.
- High, patched: Retained rows require stamped projection ownership as well as current request criteria, generation, tenant and user. A mounted same-generation user switch proves previous-user rows are not returned.
