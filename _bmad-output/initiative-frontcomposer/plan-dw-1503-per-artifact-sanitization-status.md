---
title: 'Track per-artifact sanitization status in accessibility evidence pack YAML (DW-1503)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: '5625302a517f753300f7465c06a8ce9584aaae5f'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The machine-readable YAML in `docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md` previously tracked only a single pack-level `sanitization_status` string while `## Evidence Manifest` tracks redaction per artifact (AC26 / CR-12-5-Def02 / EC-23). That left no machine-readable per-artifact sanitization record, no automated parity check against `## Evidence Manifest`, and no fail-closed enforcement when external screenshots, recordings, or logs are attached.

**Approach:** Preserve pack-level `sanitization_status` (`passed` | `pending` | `failed`) as the compatibility summary rollup and add a required closed per-artifact `artifact_sanitization_status` mapping (`<artifact_id>: { status, redaction }`) to the pack YAML schema. Enforce fail-closed schema validation, rollup derivation, strict 1:1 `## Evidence Manifest` parity (rejecting missing, phantom, duplicate, or drifting artifacts), and strict redaction verification for external, media, and log artifacts in `eng/validate-accessibility-evidence-pack.mjs`. Update `release-candidate-2026-05-15-evidence-pack.md`, `README.md` (preserving the exact two YAML example blocks), and `manual-log-template.md`, and add comprehensive unit and CLI coverage in `tests/eng/validate-accessibility-evidence-pack.test.mjs`.

</frozen-after-approval>

## Implementation Notes

- Extended `eng/validate-accessibility-evidence-pack.mjs` with fail-closed per-artifact sanitization tracking and `## Evidence Manifest` parity checks:
  - Added required top-level `artifact_sanitization_status` YAML mapping keyed by valid, case-insensitively unique artifact IDs (`^[A-Za-z0-9][A-Za-z0-9._-]*$`), where each entry is a closed `{ status, redaction }` mapping (`status` in `passed | pending | failed`; `redaction` in `clean | redacted | pending-redaction | failed | not-applicable`).
  - Enforced exact `(status, redaction)` compatibility (`passed` -> `clean | redacted | not-applicable`; `pending` -> `pending-redaction`; `failed` -> `failed`) and exact pack-level `sanitization_status` rollup (`failed` dominates `pending`, which dominates `passed`; non-blocked classifications require `sanitization_status: "passed"` and at least one `passed` artifact entry).
  - Exported `parseManifestSanitizationResult` and updated `validateEvidenceManifest` to require `Artifact id` and `Sanitization result` columns (alongside `Path or immutable ref`), reject raw HTML or duplicate `Artifact id`s (exact or case-insensitive), parse canonical `Passed` / `Pending` / `Failed` statuses and optional parenthetical or prose redaction qualifiers, and enforce strict 1:1 bijection and status/redaction agreement between `artifact_sanitization_status` and `## Evidence Manifest`.
  - Enforced strict redaction rules for external, media, and log artifacts (detected via `Artifact type`, external GitHub URLs, or media/log/archive file extensions including percent-encoded filenames): `redaction: "not-applicable"` is forbidden and `passed` manifest rows must explicitly record `clean` or `redacted`.
- Updated `docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md` with per-artifact `artifact_sanitization_status` entries for `EV-PACK-2026-05-15`, `EV-README-2026-05-15`, and `EV-TEMPLATE-2026-05-15` and aligned manifest `Sanitization result` cells (`Passed (clean): ...`).
- Updated `docs/accessibility-verification/README.md` (preserving the exact two ` ```yaml ` example blocks) and `docs/accessibility-verification/manual-log-template.md` to document `artifact_sanitization_status`, redaction vocabulary, rollup rules, and external/media redaction requirements.
- Updated existing fixtures and added 5 new test groups in `tests/eng/validate-accessibility-evidence-pack.test.mjs` covering valid internal/external/media/mixed-status packs, schema/key/vocabulary/rollup failures, missing/phantom/duplicate manifest parity failures, external/media redaction enforcement, `parseManifestSanitizationResult` edge cases, and CLI `--check-links` + drift checks.
- Verified zero `.cs` files, submodules, or workflow files were modified and zero existing C# governance tests reference `sanitization_status` or `docs/accessibility-verification/`.

## Plan Change Log

- None.

## Review Triage Log

- Self-review caught three edge cases and hardened all of them before final verification:
  1. `extractCellPlainText` previously skipped any `html` token starting with `<!--`; tightened it to require a single properly closed HTML comment (`<!--...-->` with no trailing HTML) so `<!-- note --><b>Passed</b>` fails closed as raw HTML.
  2. `parseManifestSanitizationResult` now rejects contradictory `not-applicable` / `redacted` prose trailing an explicit parenthetical qualifier (e.g., `Passed (clean): not-applicable` or `Passed (not-applicable): redacted tokens`).
  3. Expanded `sensitiveArtifactExtensionPattern` to cover additional media/archive capture formats (`.tif`, `.tiff`, `.heic`, `.ogg`, `.tar`, `.gz`, `.tgz`), with regression coverage added in `tests/eng/validate-accessibility-evidence-pack.test.mjs`.

## Verification

- `node --test tests/eng/validate-accessibility-evidence-pack.test.mjs`: 34 passed, 0 failed, 0 skipped.
- `node eng/validate-accessibility-evidence-pack.mjs --check-links`: exited 0 (`Accessibility evidence pack YAML schema, final classification, and link-rot checks are valid.`).
- `pwsh -NoLogo -NoProfile -File ./eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`: exited 0 (`Docs validation passed. Evidence manifest: artifacts/docs/validation-manifest.json`). Note: unflagged `pwsh ./eng/validate-docs.ps1` fails during `dotnet build Hexalith.FrontComposer.slnx --configuration Release` solely due to pre-existing upstream `NU1903` advisories on `System.Text.Json 11.0.0` and `Microsoft.Bcl.Cryptography 10.0.2`.
- `git diff --check` and UTF-8 BOM check across all modified/created files: passed with zero warnings and zero BOMs.
