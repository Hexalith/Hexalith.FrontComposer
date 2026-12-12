---
title: 'Persist publisher partial-publish incidents durably (DW-1675)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '9f121d879c893de7f2744002111edfe9e90692cf'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/implementation-artifacts/rel-3-enforce-fr24-pre-publish-and-reconcile-releases.md', '_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** In `eng/release_prepublish.py`, `_record_incident(...)` returned early without replacing the stale `classification: "none"` placeholder or emitting any operator output if `eng/release_evidence.py partial-publish-incident` exited non-zero, and when it succeeded the sanitized incident record was surfaced only in the ephemeral job log. Meanwhile, `.github/workflows/release-publish.yml` is pinned by exact `reusable.commit` + `reusable.blob_sha256` in `eng/dependency-graph-policy.json` (`evaluator_authorizations.release`, verified by `tests/eng/test_workflow_source_closure.py::test_live_repository_workflows_match_evaluator_authorizations`) and governed by AD-13 two-phase activation (with G-8 owning the future `release-publisher-evidence-*` artifact upload).

**Approach:** Harden `eng/release_prepublish.py` `_record_incident(...)` without modifying `.github/workflows/release-publish.yml`, `.github/workflows/ci.yml`, `.github/workflows/release.yml`, or any `Hexalith.Builds` pin:
1. Always materialize a schema-valid `frontcomposer.partial-publish-incident.v1` JSON file at `release-evidence/partial-publish-incident.json`, atomically falling back to a sanitized typed incident record (`manifest_seal: {}`, diagnostic note) whenever `eng/release_evidence.py partial-publish-incident` fails, raises `OSError`, or leaves the file absent, unreadable, or still a placeholder.
2. Persist a bounded, sanitized Markdown incident section (including the sanitized JSON record) to `$GITHUB_STEP_SUMMARY` whenever configured in the environment — a durable GitHub Actions channel that survives failed `semantic-release` steps and runner teardown — alongside the existing sanitized job-log echo.
3. Preserve all existing trust boundaries (`manifest_seal` restricted to valid lowercase 64-hex `sha256` in durable channels, active secret/token/path/control-character sanitization before truncation, never raising out of `_record_incident` to mask `PhaseFailure`, and scoping `--work-root` test invocations so CI governance tests do not pollute the host CI job's `$GITHUB_STEP_SUMMARY`).

</frozen-after-approval>

## Implementation Notes

- Audited `.github/workflows/release-publish.yml` governance before editing:
  - `eng/dependency-graph-policy.json` (`evaluator_authorizations.release`) pins `.github/workflows/release-publish.yml` as the exact `reusable` workflow (`commit: 31c6ecd0dc36c6e970ac1f10ea1187f4c6f2dd9a`, `blob_sha256: feb91ab4482f22f50511a45cf5b7e35fb70ff42478f87f09acb3b9fa3a94a986`), and `tests/eng/test_workflow_source_closure.py::test_live_repository_workflows_match_evaluator_authorizations` enforces exactly one `release` authorization row matching `release.yml` whose `reusable.blob_sha256` equals the live `release-publish.yml` blob.
  - Per AD-13 (`_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md#ad-13-builds-pin-activation`), a changed same-repository `release-publish.yml` has no fixture fallback and cannot self-authorize in a single commit; G-8 separately owns adding `if: always()` `release-publisher-evidence-*` artifact upload to `release-publish.yml`. Therefore `.github/workflows/release-publish.yml` was intentionally left untouched, and publisher-side durability is achieved via `$GITHUB_STEP_SUMMARY` plus guaranteed atomic disk persistence of `release-evidence/partial-publish-incident.json`.
- Updated `eng/release_prepublish.py`:
  - Added `_sanitize_incident_text`, `_sanitize_incident_field`, `_sanitize_incident_value`, and `_sanitize_incident_record` to redact active environment secrets (`NUGET_API_KEY`, `NUGET_SYMBOL_API_KEY`, `GITHUB_TOKEN`, `GH_TOKEN`), Bearer/GitHub/NuGet/OpenAI/Slack token shapes, credentialed URLs, PEM markers, Unix/Windows paths, ANSI escapes, control/newline characters, and leading `::` workflow commands before truncation while keeping `manifest_seal` strictly bounded to `{"algorithm": "sha256", "hash": <64-hex>}` or `{}`.
  - Added `_parse_run_attempt`, `_build_fallback_incident`, and `_atomic_write_json` (temp file in destination directory + `os.replace`, cleaning up on failure) so `_record_incident` always replaces any stale placeholder with a schema-valid `frontcomposer.partial-publish-incident.v1` JSON record even when `eng/release_evidence.py partial-publish-incident` fails, raises `OSError`, or exits 0 without writing valid incident JSON.
  - Added `_markdown_inline_text`, `_markdown_inline_code`, `_format_incident_step_summary`, and `_append_incident_step_summary` to append a bounded (`<= 8192` chars) sanitized Markdown section + fenced JSON block to `$GITHUB_STEP_SUMMARY` when configured, with backtick escaping so Markdown structure cannot be broken.
  - Hardened `_record_incident` with outer exception containment so I/O or summary failures never raise and mask the caller's `PhaseFailure`.
  - Scoped `cmd_publish` (`--work-root`) via `_WORK_ROOT_STEP_SUMMARY_BASE` and `_publish_with_base` so test-only `--work-root` invocations (such as `ReleaseModelGovernanceTests` running inside CI) do not pollute an external host `$GITHUB_STEP_SUMMARY`, while production publishes and scoped `--work-root` summaries write normally.
- Updated `tests/eng/test_release_prepublish.py`:
  - Replaced `test_record_incident_preserves_the_placeholder_if_the_writer_fails` with `test_record_incident_writes_typed_fallback_and_summary_when_writer_fails` covering non-zero exit, `OSError`, and exit-0 stale-placeholder cases.
  - Updated `test_verify_prepared_persists_incident_when_restored_manifest_verification_fails` to assert both sanitized job-log echo and `$GITHUB_STEP_SUMMARY` output.
  - Added `test_record_incident_handles_missing_and_corrupt_sealed_manifest_end_to_end`, `test_record_incident_sanitizes_secrets_tokens_paths_and_bounds_step_summary`, `test_record_incident_never_raises_when_disk_or_summary_writes_fail`, and `test_publish_work_root_suppresses_external_step_summary_but_allows_scoped_summary`.

## Plan Change Log

- None.

## Review Triage Log

- Self-review & test feedback caught two edge cases before final verification:
  1. In `_format_incident_step_summary`, the `- **Diagnostics:**` Markdown bullet line initially passed raw backticks from diagnostic text, allowing triple backticks (` ``` `) outside the fenced JSON block. Added `_markdown_inline_text` (replacing backticks with `'`) for prose bullets alongside `\u0060\u0060\u0060` escaping in the JSON block; verified `appended.count("```") == 2`.
  2. Recognized that `ReleaseModelGovernanceTests` invokes `eng/release_prepublish.py publish --work-root <temp>` inside GitHub Actions CI where `GITHUB_STEP_SUMMARY` is inherited from the runner; scoped `--work-root` runs to skip external `GITHUB_STEP_SUMMARY` paths outside the work root while keeping production and scoped-test summary writes intact.

## Verification

- `PYTHONDONTWRITEBYTECODE=1 python3 -m unittest tests/eng/test_release_prepublish.py tests/eng/test_release_contract.py tests/eng/test_release_evidence_v2.py tests/eng/test_workflow_source_closure.py tests/eng/test_release_disposition.py tests/eng/test_dependency_graph.py tests/eng/test_dependency_handoff.py`: passed `504` tests (`OK (skipped=2)` — 2 Windows-only subtests in `test_dependency_graph.py`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests -class Hexalith.FrontComposer.Shell.Tests.Governance.ReleaseModelGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.Story124RedPhaseDefTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests`: passed `146/146` (`0` errors, `0` failures, `0` skips).
- `python3 eng/dependency_graph.py --root . validate --commit "$(git rev-parse HEAD)"`: exited `0` (`"ok": true`, 76 edges, 9 selectors validated).
- `python3 -m py_compile eng/release_prepublish.py tests/eng/test_release_prepublish.py`, `git diff --check`, and UTF-8 BOM check: all exited `0` with no BOMs or whitespace errors.
