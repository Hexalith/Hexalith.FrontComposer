---
title: 'Pass NuGet publication credentials through the environment (DW-1671)'
type: bugfix
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: 'e29118be29d8d764e854a81f1aaff80f1f66f14c'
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

**Problem:** The publisher requires a temporary NuGet API key from the workflow environment but passes that key again as a child-process argument. Process-list observation can disclose it during every package or symbol upload.

**Approach:** Use the pinned NuGet CLI's package and symbol environment variables. A missing credential still blocks publication, both kinds of sealed artifact still upload exactly once, and captured child output cannot write the credential to release logs.

</frozen-after-approval>

## Implementation Notes

The repository pins SDK 11.0.100 with NuGet 8.0, which documents both environment variables in `dotnet nuget push --help`. The two push types share the OIDC key provided by the release workflow. The sealed audit, public endpoint, independent symbol push, and incident behavior are unchanged.

## Review Triage Log

- Quick review, no findings. The independent coordinator confirmed that only the NuGet child credential handoff and bounded failure log change and that the missing-key check, explicit symbol push, and sealed artifact gates remain effective.

## Verification

- Three focused regressions passed. The baseline exposed the fake credential in both child argument vectors and leaked a fragment of a simulated echoed key when the failure detail was truncated.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests.eng.test_release_prepublish` passed (30 tests, no skips).
- The actual .NET SDK 11.0.100 / NuGet 8.0.0-rc CLI pushed one synthetic package and one synthetic symbols package to independent routes of a loopback-only fixture. Both request headers matched the synthetic environment-only key. No real credential or external endpoint was used.
- Python syntax compilation of both changed Python files and a scoped `git diff --check` passed.
