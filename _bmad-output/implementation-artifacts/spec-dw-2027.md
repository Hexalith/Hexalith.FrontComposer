---
title: 'DW-2027 Keep customization exceptions out of the framework logger'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Stock Blazor error boundaries forward actual adopter exceptions to the framework logger before the Level 2, Level 3, and Level 4 customization hosts render safe fallback and diagnostic content. A throwing Level 2 template mounted by Level 4 has the same exposure.

**Approach:** Keep the existing Blazor rendering and recovery lifecycle, but suppress its duplicate raw exception log only inside the three customization-owned boundaries. Keep each host's structured warning, safe diagnostics, fallback order, and recovery behavior. Verify the framework logger receives no exception in tests that exercise the three fault paths and nested Level 4 fallback.

</frozen-after-approval>

## Implementation Notes

- Extend the existing bUnit throwing-fallback regression for each customization host to observe the framework logger as well as the host's structured warning and diagnostics. The Level 4 matrix already varies nested template failure.

- `FcCustomizationErrorBoundary` changes only `OnErrorAsync`. It keeps Blazor's normal child/error rendering, error count and recovery, while the three owning hosts keep their existing support-safe warning and development diagnostic paths. The generated default fallback boundary stays unchanged.
- The unrelated stock boundary control still sends its exception through the framework logger, proving suppression is local. The nested Level 4 matrix covers both throwing default fragment forms with and without a throwing Level 2 template.
- On the unmodified production code, `run-with-temp dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method "*Render_ThrowingGeneratedFallback_IsContainedWithoutRecursiveRecovery"` failed all 8 rows at the logger assertion. Both nested template rows saw two framework logger calls. The red fixture had already passed all preceding containment and render assertions.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1` passed with no warnings or errors. Running the Release test assembly with `-class "*FcProjectionTemplateHostTests" -class "*FcProjectionViewOverrideHostTests" -class "*FcFieldSlotHostTests" -class "*FatalExceptionGuardGovernanceTests"` passed all 64 tests.
- The same build and runner commands with Debug and the Debug test assembly passed with no warnings or errors and 74 tests, including the development-only diagnostic assertions. No dependency overrides were needed for either Shell build.
- Review follow-up captures the actual ILogger exception argument and checks distinct primary, nested-template, and generated-fallback sentinels. The nested matrix requires exactly one sanitized HFC2115 host warning when its Level 2 template throws and none otherwise, with matching Development sink events. Debug invokes the real Level 2 and Level 3 diagnostic panels' Retry callback and checks that a recurrent fault publishes one new safe warning and diagnostic without invoking the framework logger.

## Review Triage Log

- Medium, patched: Host warning fixtures inspect both the complete formatted message and the exception object against separate adopter canaries.
- Medium, patched: Nested Level 2 warning and Debug sink coverage now verify diagnostic identity, count, level, and redaction.
- Low, patched: The Level 2 and 3 Development Retry callbacks exercise recovery through the redacting boundary.
