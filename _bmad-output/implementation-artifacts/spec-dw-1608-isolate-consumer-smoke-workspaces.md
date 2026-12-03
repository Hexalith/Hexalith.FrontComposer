---
title: 'DW-1608 Isolate consumer smoke workspaces'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Package consumer smoke runs use and recursively clear a fixed workspace, so overlapping runs can destroy each other's files and failed runs leave scratch data behind.

**Approach:** Give each run an owned disposable workspace and clean it up on exit. Use the system temporary directory by default and treat an explicitly supplied work directory as a parent that the validator does not delete.

</frozen-after-approval>

## Implementation Notes

- Both generated consumers, their NuGet cache and their configuration stay within one unique `TemporaryDirectory` for the duration of a run. This directory is removed after either success or an exception.
- An explicit `--work-directory` supplies the parent and is never cleared. Both the shared CI invocation and the release prepublish invocation omit that option and continue to use an isolated system temporary directory.
- Empty Directory.Build.props, Directory.Build.targets and Directory.Packages.props at the workspace root prevent MSBuild from applying settings of a checkout containing the temporary directory. A real `dotnet msbuild -getProperty` probe from an artificial checkout loaded three ancestor sentinel properties for an unguarded control and none for either guarded consumer.
- `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 -m unittest -v tests.eng.test_validate_consumer_package_references` passes all three regressions for workspace defaults, overlapping runs and cleanup after a failed build. The failure-cleanup regression failed against the original implementation.

## Review Triage Log

- **Patch:** Guard generated consumers against ancestor MSBuild and central package imports, and test the subprocess/cache boundary through build failure.
- **Low:** Forced SIGTERM cannot unwind standard Python temporary-directory cleanup. Signal lifecycle changes are outside the ordinary success/failure guarantee.
