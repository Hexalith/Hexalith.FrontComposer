---
title: 'DW-2030 Verify feedback and download source metadata'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The existing packaged feedback API manifest detects CLR member-type changes, but source callers can still lose parameter defaults, nullable annotations, or access to a property setter without invalidating the manifest.

**Approach:** Add a test-owned baseline of reflected source metadata for the same Shell feedback surface and its public Contracts.UI download and freshness types. Lock parameter defaults, nullable metadata at every level of signatures, and property accessor visibility and set/init behavior. Leave both the packaged manifest and binary package validation unchanged.

</frozen-after-approval>

## Implementation Notes

- The existing Shell CLR-manifest assertion still reads the packaged manifest without changing its format. A separate Verify snapshot covers the same Shell types and the Contracts.UI download and freshness namespaces, including the consumer-facing interface and reconciliation request.
- The snapshot uses reflected parameter names, optional flags and values, recursively reports nullable type positions, distinguishes read and write nullability where different, and records accessor visibility, init-only setters and required properties. Ordering and formatted constants are culture independent.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1` succeeded with zero warnings and errors. The Release runner with `-class '*FcFeedbackPublicApiTests' -class '*FcBrowserDownloadServiceTests'` passed all 17 tests.
- A disposable control compiled exact copies of the download interface and reconciliation request, and the test formatter matched the accepted snapshot for both. The independent mutations removed the default from `IFcBrowserDownloadService.DownloadJsonAsync`, changed the nested `IDisposable` parameter in `FcOptimisticReconcileRequest.WaitForSubscriptionAsync` to `IDisposable?`, and changed `FcOptimisticReconcileRequest.RetryInterval` from `init` to `set`. Each compiled mutant was rejected. The controls did not change tracked production files.

- Review follow-through includes the nullable flow attributes on parameters, returns, properties and accessors, operator signatures, and constructor `SetsRequiredMembers` metadata. The test fixture checks getter/setter absence versus restricted visibility, required init-only properties, conditional flow attributes, and a nullable conversion. The reviewed Release build passed with zero warnings and errors, and all 18 focused tests passed.

## Review Triage Log

- Medium, patched: Parameter and return flow annotations are recorded with their arguments and exercised by the fixture.
- Low, out of scope: Extension invocation syntax is independent of parameter defaults, nullability, and property metadata. This test does not replace the packaged shape checks.
- Medium, patched: Required-member constructor attributes are included and tested.
- Low, patched: Public operators and conversions participate in the nullable source contract.
- Low, out of scope: Enum storage width is a binary representation concern, not part of this source-metadata item.
- Low, patched: Formatter fixtures assert public/restricted/missing accessors and the spec records repeatable synthetic controls.
