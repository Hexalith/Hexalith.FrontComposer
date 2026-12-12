---
title: 'Enforce trusted accessibility evidence links and link-rot checks (DW-1507)'
type: bugfix
ticket: ''
created: '2026-12-12'
status: built
baseline_revision: 'd6d4bb5a59f04ce88da5f8dba8e31f2e1e15f257'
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

**Problem:** AC14 and `docs/accessibility-verification/README.md` allowed external evidence links without defining trusted-domain or immutability rules, and no link-rot detection mechanism existed to catch missing repository-relative files or retired external artifact URLs.

**Approach:** Define explicit trusted external origin, immutability, normalized repository-relative path, and link-rot verification rules in `docs/accessibility-verification/README.md` and `docs/accessibility-verification/manual-log-template.md` (preserving the exact two YAML example blocks in `README.md` and leaving `DW-1503` untouched). Enforce the trusted-origin, immutability, and safe-path rules unconditionally in `eng/validate-accessibility-evidence-pack.mjs` across `stakeholder_sign_offs.*.evidence_ref` and `## Evidence Manifest`, and add fail-closed `--check-links`, `--repo-root <dir>`, and `--check-remote-links` link-rot checks plus comprehensive unit and CLI coverage in `tests/eng/validate-accessibility-evidence-pack.test.mjs`.

</frozen-after-approval>

## Implementation Notes

- Added `validateEvidenceReference` in `eng/validate-accessibility-evidence-pack.mjs` to enforce fail-closed rules on every `signed` stakeholder `evidence_ref` and every reference or link in `## Evidence Manifest` (including Markdown links, inline code spans, plain URLs, and raw HTML `href`/`src` attributes):
  - Trusted external URLs must be HTTPS-only on `https://github.com/Hexalith/Hexalith.FrontComposer/` (normalizing uppercase hostnames/schemes cleanly while rejecting trailing-dot hosts, untrusted domains, URL shorteners, wrong repositories, `http://`, `file://`, `ftp://`, `javascript:`, `data:`, protocol-relative `//`, embedded credentials/userinfo, explicit ports, backslashes, trailing slashes, duplicate slashes, dot-segment or percent-encoded/nested-encoded traversal, query strings / token leaks, and invalid fragments).
  - Canonical immutable GitHub path shapes only: `/actions/runs/<id>` (with optional `/attempts/<n>`, `/jobs/<n>`, or `/artifacts/<n>`), `/releases/tag/<tag>`, `/commit/<40-hex>`, `/blob/<40-hex>/<path>`, `/pull/<n>` (with optional `/commits/<40-hex>`), `/issues/<n>`, and `/discussions/<n>` (rejecting mutable `/blob/main/...`, `/tree/...`, `/releases/latest`, and all-zero SHAs).
  - Repository-relative paths must be normalized POSIX file paths with no leading `/`, no trailing `/`, no backslashes, no Windows drive paths, no `file://`, no colons, no query strings, no whitespace/control characters, and no `.` / `..` or percent-encoded traversal.
- Added `--check-links` (verifying every referenced repo-relative path exists as a regular file inside the repository root without symlink escape), `--repo-root <dir>` (requiring `--check-links`), and `--check-remote-links` / `verifyExternalEvidenceLinks` (probing deduplicated trusted external GitHub URLs via `HEAD` with `GET` fallback on HTTP `405`/`501`, optional `GITHUB_TOKEN` on `github.com` only, failing closed on `404`/`410`, `401`/`403`, `5xx`, timeouts, and any redirect leaving `https://github.com/Hexalith/Hexalith.FrontComposer/`).
- Documented the normative trust, immutability, repository-relative path, automated `--check-links` / `--check-remote-links`, manual `gh`/`curl`, and remediation rules in `docs/accessibility-verification/README.md` (preserving the 2 YAML blocks) and `docs/accessibility-verification/manual-log-template.md`.
- Self-review caught and tightened four edge cases: rejecting arbitrarily nested percent-encoding (`%2525252e%2525252e`), replacing stateful global regex `.test()` on codespans with a non-global pattern, removing `Range: bytes=0-0` on `GET` fallback to prevent HTTP `416` on empty responses (cancelling the response body stream instead) while adding a `GITHUB_TOKEN` hint on redirects to `https://github.com/login`, and failing closed on malformed non-string/non-object entries in `verifyExternalEvidenceLinks`.
- Scoped strictly to DW-1507; `docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md` and `DW-1503` (per-artifact `sanitization_status`) were left untouched.

## Verification

- `node --test tests/eng/validate-accessibility-evidence-pack.test.mjs`: 29 passed, 0 failed, 0 skipped.
- `node eng/validate-accessibility-evidence-pack.mjs`: exited 0.
- `node eng/validate-accessibility-evidence-pack.mjs --check-links`: exited 0.
- `pwsh -NoLogo -NoProfile -File ./eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild`: passed.
- `DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj --configuration Release --no-artifact-post-processing --filter-class '*DocsSiteValidationTests'`: 109 passed, 0 failed, 0 skipped.
- Hygiene checks (`git diff --check`, UTF-8 BOM check, `bash eng/check-committed-files.sh`, and `npx --no -- commitlint --edit`) passed.
