# Manual Screen Reader Verification Log

## Per-Status Required Fields

Use this matrix to identify which fields are required for the canonical status selected for a row. Field labels match the entries in the "Log Fields" section below. Core identity fields (Stable gate id, Task ids, Acceptance criteria ids, Release branch or tag, Commit or immutable artifact reference, Canonical status) are always required.

| Canonical status | Required fields beyond core identity |
| --- | --- |
| `completed` | Evidence id (`evidence_id`); Date; Tester (human only; see Tester field note); Environment (see mapping below); Specimen route or flow; UX baseline or responsive tier; Result: Pass or Fail; Issue links (required when Result=Fail); Reviewer or sign-off owner; Approval references (one per required approver); Sanitization status; Evidence attachment paths or links |
| `not performed` | Owner; Release impact; Reason; Next action (Decision needed); Reopen event or revalidation trigger |
| `blocked` | Owner; Release impact; Blocker ref; Decision needed; Reopen event or revalidation trigger |
| `accepted v1 constraint` | Owner; Release impact; Downstream consumer impact; Adopter communication need; Evidence reference; Expiry or revalidation trigger; Reopen event; Approval references (one per canonical role: Product, Quality/Test, Accessibility/Stakeholder, Release Owner) |
| `post-v1 roadmap` | Owner; Story or roadmap reference; Target release or non-planning rationale; Release impact; Reopen event |

## Log Fields

- Stable gate id (`gate_id`):
- Evidence id (`evidence_id`, required for `completed`):
- Task ids:
- Acceptance criteria ids:
- Release branch or tag:
- Commit or immutable artifact reference:
- Date (`date`, use `YYYY-MM-DD`):
- Tester (human only for manual AT/device `completed` rows; AI-agent identifiers such as model names are valid as `Prepared by` on a pack, never as the tester of a manual `completed` row):
- Environment (`environment`, use the mapping below):
- Specimen route or flow:
- UX baseline or responsive tier:
- Canonical status: `completed` / `not performed` / `blocked` / `accepted v1 constraint` / `post-v1 roadmap`
- Result if completed: Pass / Fail
- Issue links (required when Result=Fail):
- Resolution status:
- Owner:
- Release impact:
- Reason (required for `not performed`):
- Decision needed (required for `blocked`):
- Reopen event or revalidation trigger:
- Downstream consumer impact (required for `accepted v1 constraint`):
- Adopter communication need (required for `accepted v1 constraint`):
- Story or roadmap reference (required for `post-v1 roadmap`):
- Target release or non-planning rationale (required for `post-v1 roadmap`):
- Reviewer or sign-off owner:
- Approval references (list one per required approver; for `completed` the reviewer/sign-off owner; for `accepted v1 constraint` the four canonical roles Product, Quality/Test, Accessibility/Stakeholder, and Release Owner):
- Sanitization status (record per-artifact `status`: `passed` / `pending` / `failed` and `redaction`: `clean` / `redacted` / `pending-redaction` / `failed` / `not-applicable`, mirrored in both `## Evidence Manifest` as e.g. `Passed (clean): ...` or `Passed (redacted): ...` and the pack YAML `artifact_sanitization_status` mapping; external links, screenshots, recordings, traces, and logs cannot use `not-applicable` and require an explicit `clean` or `redacted` verification before `passed` — see [Machine-readable sanitization status](./README.md#machine-readable-sanitization-status)):
- Evidence attachment paths or links (must be a normalized repository-relative file path or an immutable `https://github.com/Hexalith/Hexalith.FrontComposer/...` URL; see [Trusted Evidence References and Link-Rot Policy](#trusted-evidence-references-and-link-rot-policy)):

## Date and environment

Record the local calendar date at the test environment when the check was performed, not the date the report was written or signed. Use a zero-padded calendar date in `YYYY-MM-DD` form and quote it in YAML.

Use the exact version and build reported by the OS, browser and assistive technology where those builds are available. Include the OS and browser product names and the OS release label when shown. Keep the product-reported version string. For example, do not shorten `155.0.1` to `155` or pad `2026.2` to `2026.2.0`. For bundled assistive technology with no separately reported version, set `at_version` to `bundled with <exact os field>`, copying the complete `os` value including the observed OS version and build. For example, if `os` is `macOS 26.1 (build 25B78)`, use `at_version: "bundled with macOS 26.1 (build 25B78)"`. Use the actual environment values, not the example values. Do not guess a version or use `null` for AT that was exercised.

For each `completed` row, keep `evidence_id` and the structured `environment` as sibling fields in the evidence record. The canonical gate row cites that candidate-scoped `evidence_id`. Use the values from the actual test. For example:

```yaml
date: "2026-11-14"
evidence_id: "<evidence ID>"
environment:
  os: "Windows 11 26H2 (build 10.0.26300.9974)"
  browser: "Firefox 155.0.1"
  at: "NVDA"
  at_version: "2026.2"
```

Keep all four environment keys. When the check uses assistive technology, populate both `at` and `at_version`. A manual screen-reader check requires both values and cannot use `null`. For a real-device check that did not use assistive technology, set both `at` and `at_version` to YAML `null`, as in this example.

```yaml
date: "2026-11-14"
evidence_id: "<evidence ID>"
environment:
  os: "<device OS name, exact version and build>"
  browser: "<browser name, exact version and build>"
  at: null
  at_version: null
```

## Delegation or Proxy Sign-off

If any approval recorded in this log is provided through a delegate or proxy, the following fields are required (otherwise the sign-off is treated as missing per AC34/D19):

- Delegating principal (the canonical role being represented):
- Delegate or proxy identity:
- Delegation authority (auditable reference proving the delegation was granted; must satisfy the [Trusted Evidence References and Link-Rot Policy](#trusted-evidence-references-and-link-rot-policy)):
- Delegation scope (specific approvals or gates covered):
- Delegation expiration:
- Approving role:

## Trusted Evidence References and Link-Rot Policy

Every evidence path, approval reference, delegation authority link, and Evidence Manifest entry must satisfy the normative rules in [`README.md`](./README.md#trusted-evidence-references-and-link-rot-verification):

- **Trusted external URLs (allowlisted & immutable only):** HTTPS only on `https://github.com/Hexalith/Hexalith.FrontComposer/` using canonical immutable paths (`/actions/runs/<id>`, `/releases/tag/<tag>`, `/commit/<40-hex>`, `/blob/<40-hex>/<path>`, `/pull/<n>`, `/issues/<n>`, or `/discussions/<n>`, with optional `#[A-Za-z0-9._-]+` anchors). Never record `http://`, untrusted third-party domains, URL shorteners, embedded credentials (`user:pass@`), explicit ports, query strings (`?token=...`), backslashes, trailing slashes, traversal (`..`), or mutable branch/tag links such as `/blob/main/...`, `/tree/main/...`, or `/releases/latest`.
- **Repository-relative paths:** Normalized POSIX paths only (forward slashes, no leading `/`, no trailing `/`, no `..` or `.` traversal, no `file://` URIs, no Windows drive paths, no query strings). Targets must exist as regular files inside the repository root.
- **Link-rot verification:** Before release promotion or candidate revalidation, run `node eng/validate-accessibility-evidence-pack.mjs --check-links <pack.md>` (and add `--check-remote-links` when verifying live GitHub URLs). Any missing repository file or retired external URL (HTTP `404`/`410`) invalidates the affected `completed`/`signed` gate until replacement sanitized evidence is recorded or the pack is reclassified to `blocked`.

## Notes

The gate ID identifies what is checked and stays the same when the gate is rerun. The evidence ID identifies a dated verification record and must be unique within the bound release candidate. Give a rerun its own ID, even when it covers the same gate. For example, `AT-NVDA-FIREFOX` is a gate ID and `EV-NVDA-FIREFOX-YYYY-MM-DD-01` is an illustrative evidence ID. When referring to the record outside its pack, include both its evidence ID and the immutable candidate reference. Keep attachment paths or links separate.

In the pack, cite the chosen `evidence_id` from the single canonical gate row. Keep earlier records in the evidence manifest without adding another canonical row for the same gate.

Record observed announcement quality, keyboard reachability, focus visibility, and unresolved issues. Do not mark a combination as passed unless it was manually exercised.

If the gate was not exercised, do not leave the row blank and do not mark pass. Classify it as `not performed`, `blocked`, `accepted v1 constraint`, or `post-v1 roadmap` with the per-status required fields filled in.

Do not include raw screen-reader transcripts, personal data, tenant/user values, secrets, local absolute paths, cookies, full DOM dumps, command payloads, or unbounded logs. Every retained artifact listed in `## Evidence Manifest` must have a matching per-artifact entry in the pack YAML `artifact_sanitization_status` mapping whose `status` and `redaction` values agree with the manifest `Sanitization result` column and roll up to `sanitization_status` (see [`README.md`](./README.md#machine-readable-sanitization-status)).
