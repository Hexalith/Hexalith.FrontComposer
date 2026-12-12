# Accessibility Verification

This folder holds release-branch evidence for FrontComposer accessibility and visual specimen verification.

The CI gate proves the committed generated and Shell specimen surfaces only:

- `/__frontcomposer/specimens/type`
- `/__frontcomposer/specimens/data-formatting`

Arbitrary adopter-provided custom components remain governed by the custom-component accessibility contract: accessible names, keyboard reachability, visible focus, state announcement, reduced-motion support, and forced-colors support.

## Required Release Log

Create one dated log per release branch or package-promotion candidate. Do not record pass results for audits that were not performed.

### Core identity fields (always required)

- Release branch or tag
- Commit or immutable artifact reference
- Stable gate id
- Task and acceptance-criteria ids
- Canonical gate status: `completed`, `not performed`, `blocked`, `accepted v1 constraint`, or `post-v1 roadmap`
- Reviewer or sign-off owner

### Per-status required fields

Use the per-status matrix to determine which additional fields are required for each row. The full matrix lives in [`manual-log-template.md`](./manual-log-template.md). Summary:

- `completed` requires Evidence id (`evidence_id`); Date; Tester; the template’s `environment` mapping (OS, browser and version, AT and version, with both AT values set to `null` only for real-device checks without AT); Specimen route or flow; UX baseline or responsive tier; Result (Pass / Fail); Issue links (when Result=Fail); Approval reference; Sanitization status; Evidence attachment paths or links (must satisfy the [trusted evidence reference and link-rot rules](#trusted-evidence-references-and-link-rot-verification)). The tester for a manual AT or device `completed` row must be a human; AI-agent identifiers are valid as `Prepared by` on a pack but never as the tester of a manual `completed` row.
- `not performed` requires Owner; Release impact; Reason; Next action; Reopen event or revalidation trigger.
- `blocked` requires Owner; Release impact; Blocker ref; Decision needed; Reopen event or revalidation trigger.
- `accepted v1 constraint` requires Owner; Release impact; Downstream consumer impact; Adopter communication need; Evidence reference; Expiry or revalidation trigger; Reopen event; Approval references for the four canonical roles (Product, Quality/Test, Accessibility/Stakeholder, Release Owner).
- `post-v1 roadmap` requires Owner; Story or roadmap reference; Target release or non-planning rationale; Release impact; Reopen event.

The stable gate ID identifies the check. The evidence ID identifies a dated verification record and is unique within the bound release candidate. A rerun gets a new `evidence_id`. Cite the chosen ID from the single canonical gate row and retain earlier records in the evidence manifest. Outside the pack, cite the evidence ID together with the immutable candidate reference.

Sanitization/redaction status applies to every evidence path or retained artifact, regardless of canonical status.

### Release classification summary

Each release-candidate evidence pack includes a release classification summary: `ready`, `blocked`, or `ready-with-accepted-constraints` (see "Release Evidence Packs" below).

### Minimum manual matrix before release/package promotion

- NVDA with Firefox
- JAWS with Chrome
- VoiceOver with Safari

Tablet and phone fallback checks are also release-candidate gates. Classify tablet against the touch-adapted UX tier. Classify phone against the functional-fallback commitment, not full daily-use design support.

Manual assistive-technology, tablet, and phone gates are complete only when dated manual evidence exists. Automated axe, keyboard, focus, forced-colors, reduced-motion, zoom/reflow, visual baseline, and specimen-manifest evidence can support release decisions, but must not be used as a substitute for manual screen-reader or real-device completion.

## Release Evidence Packs

Release evidence packs should include one canonical row per gate. If the same gate appears in multiple tables in the same pack, the Broader Accessibility Classification table is canonical; supplemental tables (such as the Post-v1 Roadmap Register) must not contradict the canonical status. If the same gate appears across multiple pack files, the most recent pack with a matching release-candidate identity is canonical, and any contradiction blocks the release classification until resolved.

Each pack must include:

- Current evidence inventory before template or pack edits
- Manual screen-reader matrix
- Real-device matrix
- Broader accessibility classification for cross-AT, localization, RTL, zoom, forced-colors, and reduced-motion scope
- Accepted constraints register
- Post-v1 roadmap register
- Stakeholder acceptance records for Product, Quality/Test, Release Owner, and Accessibility/Stakeholder roles
- Adopter communication notes
- Evidence manifest for screenshots, recordings, exported logs, external links, or retained artifacts
- Machine-readable final classification summary

Run the local YAML schema check from the repository root before reviewing a new or updated pack. If the root Node tooling is not installed yet, run `npm ci` first. Pass the path of the pack being reviewed, or omit it to validate `docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md`.

```bash
node eng/validate-accessibility-evidence-pack.mjs docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md
```

The command checks the single fenced YAML block under `## Machine-Readable Classification` and exits nonzero for invalid YAML, duplicate or non-string keys, fields that do not match the classification schema, mismatches between the YAML classification, blockers, sign-offs, pack-level `sanitization_status`, and per-artifact `artifact_sanitization_status` (including parity with `## Evidence Manifest`), signed stakeholder entries whose `scope` or `evidence_ref` embeds a 40-character commit SHA that contradicts `release_candidate.commit`, or evidence references in `stakeholder_sign_offs.*.evidence_ref` or `## Evidence Manifest` that violate the trusted-origin, immutability, or repository-relative path rules below.

In `## Final Release Classification`, include exactly one standalone paragraph in the form ``Final classification: `blocked` ``. Use the actual status from `final_classification`. The command compares that declaration to the YAML and enforces trusted-reference syntax on `stakeholder_sign_offs.*.evidence_ref` and `## Evidence Manifest`. Pass `--check-links` (and `--check-remote-links` when probing external GitHub URLs at a release gate) to detect missing files or rotted external URLs. The validator does not interpret other prose tables or authorize a release.

### Trusted evidence references and link-rot verification

Every evidence attachment path, stakeholder `evidence_ref`, and `## Evidence Manifest` reference must be either a **normalized repository-relative path** or a **trusted immutable external GitHub URL** under `https://github.com/Hexalith/Hexalith.FrontComposer/`. Unverified third-party links and mutable URLs are rejected fail-closed.

#### Trusted external origins and immutability rules

External evidence links must satisfy all of the following rules:

- **HTTPS and strict host/repository allowlist:** Must use `https://` on `github.com` targeting `Hexalith/Hexalith.FrontComposer` only (`https://github.com/Hexalith/Hexalith.FrontComposer/...`). Insecure `http://`, local `file://`, `ftp://`, `javascript:`, `data:`, protocol-relative `//`, other GitHub repositories, third-party file hosts, pastebins, personal drives, and URL shorteners are forbidden.
- **No credentials, explicit ports, query strings, or malformed encoding:** Must not contain embedded credentials or userinfo (`user:pass@` or `@` in authority), explicit ports (`:443`, `:8443`), backslashes (`\`), whitespace or control characters, trailing slashes, duplicate slashes (`//`), dot-segment or percent-encoded traversal (`.`, `..`, `%2e%2e`, `%2f`, `%5c`), or query parameters (`?token=...`, `?sig=...`, etc., which risk secret leaks and non-canonical references). Optional safe anchors matching `#[A-Za-z0-9._-]+` (for example `#issuecomment-123456`, `#pullrequestreview-123456`, or `#L10-L20`) are allowed.
- **Canonical immutable path shapes only:** Only the following paths under `https://github.com/Hexalith/Hexalith.FrontComposer/` are permitted:
  - `/actions/runs/<id>` (and optionally `/attempts/<n>`, `/jobs/<n>`, or `/artifacts/<n>`, with positive integer IDs)
  - `/releases/tag/<tag>` (never mutable `/releases/latest`)
  - `/commit/<40-hex-sha>` (non-zero 40-character hexadecimal commit SHA)
  - `/blob/<40-hex-sha>/<repo-file-path>` (non-zero 40-character hexadecimal commit SHA; mutable branch or tag URLs such as `/blob/main/...` or `/tree/main/...` are rejected)
  - `/pull/<n>` (and optionally `/commits/<40-hex-sha>`)
  - `/issues/<n>`
  - `/discussions/<n>`

#### Repository-relative path rules

Internal evidence references must be normalized POSIX repository-relative file paths:

- Use forward slashes (`/`) only; no leading `/` (no absolute paths), no trailing `/` (no bare directory references), no backslashes (`\`), no `file://` URIs, no Windows drive letters (`C:\...`, `C:/...`), no colons (`:`), no whitespace or control characters, no query strings (`?...`), and no `.`, `..`, empty (`//`), or percent-encoded traversal segments.
- Optional safe anchors (`#[A-Za-z0-9._-]+`) are permitted and stripped before checking file existence on disk.
- When link-rot checking is active (`--check-links`), every referenced repository-relative path must resolve to an existing regular file inside the repository root without escaping the root through symlinks.

#### Link-rot detection and release-gate verification procedure

Run automated link-rot checks before promoting a release candidate or refreshing an evidence pack:

```bash
# 1. Always-on policy + local repository-relative file existence check (deterministic, offline-safe)
node eng/validate-accessibility-evidence-pack.mjs \
  --check-links \
  docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md

# 2. Optional custom repository root for out-of-tree or worktree verification
node eng/validate-accessibility-evidence-pack.mjs \
  --check-links \
  --repo-root . \
  docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md

# 3. Release/revalidation gate: verify both repo-relative files and live HTTP reachability of trusted external GitHub URLs
GITHUB_TOKEN="$GITHUB_TOKEN" node eng/validate-accessibility-evidence-pack.mjs \
  --check-links \
  --check-remote-links \
  docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md
```

Supported link-rot options:

- `--check-links`: verifies that every repository-relative path referenced in `stakeholder_sign_offs.*.evidence_ref` (when `signed`) and `## Evidence Manifest` exists as a regular file inside the repository root (without symlink escape).
- `--repo-root <dir>`: overrides the repository root directory used by `--check-links` (requires `--check-links`; defaults to the repository root).
- `--check-remote-links`: after validating trusted-origin and immutability rules, probes each unique external `https://github.com/Hexalith/Hexalith.FrontComposer/...` URL with HTTP `HEAD` (falling back to `GET` on HTTP `405`/`501`), sending `Authorization: Bearer $GITHUB_TOKEN` (or `GH_TOKEN`) when set. Fails closed on HTTP `404`/`410` (rotted or retired artifact), `401`/`403` (missing authentication), `5xx`, timeouts, or any redirect that leaves `https://github.com/Hexalith/Hexalith.FrontComposer/`.

When investigating a flagged external URL or running a manual release-gate audit without Node, confirm immutability and reachability via GitHub CLI or `curl`:

```bash
gh run view <run-id> --repo Hexalith/Hexalith.FrontComposer
gh release view <tag> --repo Hexalith/Hexalith.FrontComposer
gh pr view <number> --repo Hexalith/Hexalith.FrontComposer
curl -fsSI "https://github.com/Hexalith/Hexalith.FrontComposer/commit/<40-hex-sha>"
```

**Link-rot remediation rule:** If an external GitHub artifact is retired or deleted (HTTP `404`/`410`), or a repository-relative evidence file is moved or removed, the affected gate cannot remain `completed` or `signed`. Either commit a sanitized replacement artifact in the repository and update the manifest, record a revalidated immutable trusted GitHub reference, or reclassify the pack to `blocked` until replacement evidence is captured.

### Automated staleness enforcement

When auditing an evidence pack against a release candidate or running a release gate, pass staleness-enforcement flags so candidate drift or expired sign-offs fail closed instead of relying solely on the `freshness_rule` text:

```bash
# Enforce exact release-candidate commit, branch/tag, commit-date floor, and sign-off age ceiling
node eng/validate-accessibility-evidence-pack.mjs \
  --expected-commit "$RELEASE_CANDIDATE_SHA" \
  --expected-branch-or-tag "$RELEASE_CANDIDATE_REF" \
  --expected-commit-date "$RELEASE_CANDIDATE_DATE" \
  --max-age-days 30 \
  docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md

# Or audit a pack directly against the current repository HEAD commit and committer timestamp
node eng/validate-accessibility-evidence-pack.mjs \
  --check-head \
  --max-age-days 30 \
  docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md
```

Supported staleness options:

- `--expected-commit <40-hex-sha>`: validates a non-zero 40-character hexadecimal SHA (normalized case-insensitively) and fails closed if `release_candidate.commit` does not match, including when a `blocked` pack still records `commit: "unbound"`. When signed approvals exist on a drifted commit, the failure reports that those approvals must be revalidated or reset to `pending`. Mutually exclusive with `--check-head`.
- `--check-head`: resolves the current repository `HEAD` commit SHA and committer ISO-8601 timestamp via Git (`git log -1 --format=%H%n%cI HEAD`) and enforces both the `release_candidate.commit` match and that no `signed` stakeholder approval predates `HEAD`'s committer timestamp (accounting for the UTC-12 timezone floor). Fails closed if Git or `HEAD` is unavailable. Mutually exclusive with `--expected-commit` and `--expected-commit-date`.
- `--expected-branch-or-tag <ref>`: enforces an exact match against `release_candidate.branch_or_tag`.
- `--expected-commit-date <YYYY-MM-DD>`: enforces that every `signed` stakeholder approval date is on or after the specified calendar date.
- `--max-age-days <positive-int>`: enforces that every `signed` stakeholder approval date is within the specified number of calendar days of the UTC reference date (and not more than one calendar day in the future).
- `--now <YYYY-MM-DD|ISO-8601-with-tz>`: deterministic reference date or timezone-qualified ISO-8601 timestamp for `--max-age-days` (requires `--max-age-days`).

CLI validation is fail-closed: unknown flags, missing or malformed option values, duplicate flags, extra positional paths, and mutually exclusive flag combinations exit with code `2`. Schema, prose, Git `HEAD` resolution, or staleness violations exit with code `1`. Default invocation with no staleness flags remains backwards-compatible for pre-release `blocked` packs whose `release_candidate.commit` is `unbound`.

This enforcement covers machine-readable candidate identity, commit-reference consistency on signed approvals, and sign-off date freshness. Row-specific environment changes (browser, OS, AT version, device, route or flow, UX baseline, or responsive tier) still require manual review during candidate refresh.

### Machine-readable stakeholder sign-offs

In new or updated packs, record `stakeholder_sign_offs` as a mapping with one entry per stakeholder gate. Keep the four canonical gate IDs and their role labels from the Stakeholder Acceptance table.

| Gate ID | Role |
| --- | --- |
| `STAKEHOLDER-PRODUCT` | Product |
| `STAKEHOLDER-QUALITY` | Quality/Test |
| `STAKEHOLDER-RELEASE-OWNER` | Release Owner |
| `STAKEHOLDER-ACCESSIBILITY` | Accessibility/Stakeholder |

Each entry includes `role`, `status`, `date`, `scope`, and `evidence_ref`.

- Use `pending` when no valid approval is recorded. Set `date` and `evidence_ref` to YAML `null` and describe the gate's intended scope.
- Use `signed` only with a quoted date in `YYYY-MM-DD` format and an auditable reference proving approval for the named gate, role, and scope on the exact immutable `release_candidate.commit`. A branch or tag by itself does not establish that identity. If the candidate is rebound, revalidate each approval for the new commit before counting it. Without revalidation, record that gate as `pending` for the new candidate.

Use `stakeholder_sign_offs` for machine-readable status by gate. Keep the corresponding Stakeholder Acceptance table row consistent, including its approver and any required delegation evidence. Keep `sign_off_refs` as a flat display list of signed `evidence_ref` values in the gate order above. Do not infer the approving role, scope, or status from this list, even in a legacy pack that lacks the structured mapping.

If the structured records, the table, `sign_off_refs`, `residual_gates`, `blockers`, or the final classification disagree, hold the classification at `blocked` until the evidence and records agree. For example, when three roles are signed and the Release Owner is pending, that gate stays in `residual_gates`, the blocker identifies the missing approval, and the pack remains `blocked`.

### Per-row `post-v1 roadmap` rule

Per-row `post-v1 roadmap` status is provisional. AC23 is satisfied at pack level whenever the overall `final_classification` is `blocked`. When a future pack proposes `ready` or `ready-with-accepted-constraints`, each ROADMAP-* row must obtain Product, Accessibility/Stakeholder, and Release Owner approval references before being claimed as roadmap rather than `blocked`. Approval references are recorded in the Post-v1 Roadmap Register.

### Roadmap reopen check

At each release-candidate refresh, compare the proposed candidate with the previous
reviewed candidate. Inspect changes to the supported accessibility commitments,
specimen routes, and existing checks. Review new or updated adopter issues and
Product, Accessibility/Stakeholder, or Release Owner decisions since the last
review. A label, an unscoped request, or a new candidate SHA alone is not a
trigger. A change to a checked route or baseline means rerun the affected check,
not that the broader roadmap scope was approved. Record regressions in required
checks on those gates without waiting for a roadmap decision.

When both commits are available locally, start the comparison from the
repository root. Set `previous_candidate` and `current_candidate` to the two
reviewed commit SHAs.

```bash
git diff --name-status "$previous_candidate" "$current_candidate" -- \
  docs/accessibility-verification docs/reference/components tests/e2e samples/Counter \
  src/Hexalith.FrontComposer.Shell src/Hexalith.FrontComposer.SourceTools
```

Open the matching diffs to identify the changed commitment or check, including
changes to shared helpers, fixtures, and the specimen manifest. An empty list
does not rule out relevant changes elsewhere, such as a browser dependency
update. Review those inputs before deciding no rerun is needed. Use the current
candidate checkout for reruns. The [manual walkthrough](story-13-6-manual-walkthrough.md)
describes the human checks. Use `npm run test:e2e:a11y` for current automated
specimen coverage. Record a named test and failing assertion or a reproducible
manual observation, not an infrastructure error or a screenshot alone.

| Roadmap row | Reopen for owner review when this evidence exists |
| --- | --- |
| `ROADMAP-CROSS-AT-EXPANSION` | A linked scope decision or adopter issue names an additional AT/browser pairing and the journey that needs it, or a dated manual check shows that the named pairing misannounces state or cannot complete the journey. Record versions and distinguish the pairing from the three required pairings. |
| `ROADMAP-BROAD-LOCALIZATION` | A linked scope decision or adopter issue names a locale or localized journey beyond the representative EN/FR evidence, or a candidate reproduction names the locale and shows a missing localized name, unreadable truncation, or incorrect announcement. |
| `ROADMAP-RTL-MATRIX` | A linked scope decision or adopter issue names an RTL locale and journey, or a candidate reproduction with `dir="rtl"` shows inaccessible navigation or focus order, or clipped content or controls. Record the route and direction as well as the locale. |
| `ROADMAP-ZOOM-MATRIX` | A linked scope decision adds a zoom or text-resize target, or a named check on the candidate shows lost content, failed reflow, or an unreachable control at a recorded width or magnification. Distinguish viewport emulation from actual browser zoom and record the measured reference and resulting widths for an actual zoom check. |
| `ROADMAP-FORCED-COLORS-MATRIX` | A linked scope decision adds a forced-colors platform, browser, or journey, or a named check on the candidate shows a lost focus, state, or control cue with forced colors active. Record platform/browser, route, and the missing cue. |
| `ROADMAP-REDUCED-MOTION-MATRIX` | A linked scope decision adds a reduced-motion platform, browser, or journey, or a named check on the candidate shows nonessential motion continuing or required state feedback disappearing with the preference set to reduce. Record platform/browser, route, and the observed behavior. |

Record the check date, reviewer, previous and current immutable candidate
references, and the per-row outcome in the refreshed pack. For a match, add the
sanitized issue, decision, test, or evidence reference and hand it to the named
owner in the Post-v1 Roadmap Register. Keep the existing roadmap disposition
until the owner records a decision. If the check ran and found no matching
evidence, record **no trigger observed**. If an input was unavailable or a check
could not run, record **not evaluated**, the reason, and who will follow up.
Neither outcome is a pass, approval, or change to the pack's release classification.

### Machine-readable sanitization status

Track sanitization at both the per-artifact level (`artifact_sanitization_status`) and the derived pack-level summary (`sanitization_status`).

#### Per-artifact sanitization mapping (`artifact_sanitization_status`)

Record `artifact_sanitization_status` as a YAML mapping keyed by each exact `Artifact id` from `## Evidence Manifest`. Each entry is a closed mapping with two required keys:

- `status`: one exact value from `passed`, `pending`, or `failed`.
- `redaction`: one exact value from `clean`, `redacted`, `pending-redaction`, `failed`, or `not-applicable`.

Per-artifact status and redaction rules (enforced fail-closed by `eng/validate-accessibility-evidence-pack.mjs`):

- **Status/redaction compatibility:**
  - `status: "passed"` allows `redaction` of `clean` (reviewed and confirmed free of sensitive data), `redacted` (sensitive data masked and verified), or `not-applicable` (internal non-media/non-log repository documents only).
  - `status: "pending"` requires `redaction: "pending-redaction"`.
  - `status: "failed"` requires `redaction: "failed"`.
- **External, media, and log artifacts:** For any artifact whose `Artifact type` indicates a screenshot, recording, video, audio, image, capture, transcript, log, trace, HAR, dump, attachment, or external artifact — or whose `Path or immutable ref` is an external GitHub URL or media/log file extension (`.png`, `.jpg`, `.mp4`, `.webm`, `.log`, `.har`, `.trace`, `.zip`, `.json`, `.txt`, `.html`, `.pdf`, etc.) — `redaction: "not-applicable"` is forbidden, and `passed` rows in `## Evidence Manifest` must explicitly record `(clean)` or `(redacted)` in `Sanitization result`.
- **Strict Evidence Manifest parity:** Every row in `## Evidence Manifest` must have a unique `Artifact id` (case-insensitively) and a matching entry in `artifact_sanitization_status`; missing entries, phantom/extra YAML artifacts not listed in `## Evidence Manifest`, duplicate IDs, invalid vocabulary values, or status/redaction disagreements between YAML and the manifest `Sanitization result` column (formatted as `Passed (clean): ...`, `Passed (redacted): ...`, `Pending (pending-redaction): ...`, or `Failed (failed): ...`) fail closed.

#### Pack-level summary (`sanitization_status`)

Use one exact value in `sanitization_status`:

- `passed` when `artifact_sanitization_status` records `passed` for every retained artifact or evidence path.
- `pending` when no artifact is `failed` and at least one artifact is `pending` (or sanitization review is incomplete).
- `failed` when at least one artifact is `failed` (an unresolved redaction or sanitization defect exists).

Whenever `artifact_sanitization_status` contains entries, `sanitization_status` must equal their exact rollup (`failed` dominates `pending`, which dominates `passed`); a pack cannot claim `sanitization_status: "passed"` if any artifact is `pending` or `failed`. Both `ready` and `ready-with-accepted-constraints` require `sanitization_status: "passed"` and at least one `passed` artifact entry in `artifact_sanitization_status`. A `blocked` pack may have any of the three statuses, because another gate can block a pack whose retained evidence passed redaction review. Record per-artifact redaction details in `## Evidence Manifest`; the validator enforces schema, rollup, and manifest parity, but does not inspect attachment bytes or establish that a manual review actually happened.

### Final classification

Final classification is fail-closed:

- `ready` requires every required gate to be `completed` with sanitized evidence and stakeholder sign-off for all four canonical roles (Product, Quality/Test, Release Owner, Accessibility/Stakeholder).
- `ready-with-accepted-constraints` requires every incomplete gate to be either an approved `accepted v1 constraint` (with the four-role approval references per `accepted v1 constraint` rules above) or a named `post-v1 roadmap` item with the per-row roadmap approval references.
- `blocked` is required when a required gate is `not performed`, `blocked`, missing required fields, missing an owner, missing sanitization proof, or missing required stakeholder approval.

### Examples of non-blocked YAML summaries

These examples show the shape of the Machine-Readable Classification section, not release evidence. All commit IDs, dates, and evidence references are fictional. Use the actual candidate commit and verified evidence from the matching tables and manifest. If the evidence does not meet the classification rules above, keep the pack `blocked`. Both examples assume the completed rows have no unresolved release-blocking results.

#### Ready

In this example every required gate is completed with sanitized evidence. There are no remaining gates, blockers, accepted constraints, or roadmap rows. The four `sign_off_refs` mirror the structured sign-offs in canonical gate order.

```yaml
evidence_pack_version: "example-ready.v1"
owner_story: "EXAMPLE-ACCESSIBILITY-REVIEW"
final_classification: "ready"
classification_reason: "Every required gate is completed and all four stakeholders signed for this candidate."
release_candidate:
  branch_or_tag: "example-ready"
  commit: "0000000000000000000000000000000000000000"
  freshness_rule: "Revalidate affected rows if candidate identity or row-specific evidence conditions change, including browser, OS, AT, device, route or flow, UX baseline, or responsive tier. Revalidate each sign-off for any new candidate commit, or mark it pending."
residual_gates: []
blockers: []
accepted_constraints: []
post_v1_roadmap_refs: []
sign_off_refs:
  - "example-evidence/ready/product.md"
  - "example-evidence/ready/quality.md"
  - "example-evidence/ready/release-owner.md"
  - "example-evidence/ready/accessibility.md"
stakeholder_sign_offs:
  STAKEHOLDER-PRODUCT:
    role: "Product"
    status: "signed"
    date: "2026-05-20"
    scope: "Release readiness for this candidate"
    evidence_ref: "example-evidence/ready/product.md"
  STAKEHOLDER-QUALITY:
    role: "Quality/Test"
    status: "signed"
    date: "2026-05-20"
    scope: "Release readiness for this candidate"
    evidence_ref: "example-evidence/ready/quality.md"
  STAKEHOLDER-RELEASE-OWNER:
    role: "Release Owner"
    status: "signed"
    date: "2026-05-20"
    scope: "Release readiness for this candidate"
    evidence_ref: "example-evidence/ready/release-owner.md"
  STAKEHOLDER-ACCESSIBILITY:
    role: "Accessibility/Stakeholder"
    status: "signed"
    date: "2026-05-20"
    scope: "Release readiness for this candidate"
    evidence_ref: "example-evidence/ready/accessibility.md"
sanitization_status: "passed"
artifact_sanitization_status:
  EV-READY-PACK:
    status: "passed"
    redaction: "clean"
  EV-READY-NVDA-SCREENSHOT:
    status: "passed"
    redaction: "redacted"
```

#### Ready with accepted constraints

The summary refers to these two incomplete rows in the example pack. Neither row claims a manual check was performed.

| Canonical gate | Status | Summary reference | Scope and approvals |
| --- | --- | --- | --- |
| `DEVICE-PHONE-FALLBACK` | `accepted v1 constraint` | `accepted_constraints` contains constraint ID `EXAMPLE-C01` from the Accepted Constraints Register. | This is an incomplete required gate, so it remains in `residual_gates`. All four roles approved this constraint separately from their overall stakeholder sign-offs, so it is not in `blockers`. |
| `ROADMAP-EXAMPLE-ADDITIONAL-AT-PAIRINGS` | `post-v1 roadmap` | `post_v1_roadmap_refs` contains the `story_or_roadmap_ref` value `EXAMPLE-CROSS-AT-EXPANSION-STORY` from the Post-v1 Roadmap Register. | This is optional expansion beyond the required cross-AT pairings, not an incomplete required gate. Product, Accessibility/Stakeholder, and Release Owner approved its roadmap disposition. |

```yaml
evidence_pack_version: "example-with-constraints.v1"
owner_story: "EXAMPLE-ACCESSIBILITY-REVIEW"
final_classification: "ready-with-accepted-constraints"
classification_reason: "The only incomplete required gate has an approved constraint. There are no unresolved blockers."
release_candidate:
  branch_or_tag: "example-with-constraints"
  commit: "1111111111111111111111111111111111111111"
  freshness_rule: "Revalidate affected rows if candidate identity or row-specific evidence conditions change, including browser, OS, AT, device, route or flow, UX baseline, or responsive tier. Revalidate each sign-off for any new candidate commit, or mark it pending."
residual_gates:
  - "DEVICE-PHONE-FALLBACK"
blockers: []
accepted_constraints:
  - "EXAMPLE-C01"
post_v1_roadmap_refs:
  - "EXAMPLE-CROSS-AT-EXPANSION-STORY"
sign_off_refs:
  - "example-evidence/with-constraints/product.md"
  - "example-evidence/with-constraints/quality.md"
  - "example-evidence/with-constraints/release-owner.md"
  - "example-evidence/with-constraints/accessibility.md"
stakeholder_sign_offs:
  STAKEHOLDER-PRODUCT:
    role: "Product"
    status: "signed"
    date: "2026-05-21"
    scope: "Release readiness for this candidate with EXAMPLE-C01"
    evidence_ref: "example-evidence/with-constraints/product.md"
  STAKEHOLDER-QUALITY:
    role: "Quality/Test"
    status: "signed"
    date: "2026-05-21"
    scope: "Release readiness for this candidate with EXAMPLE-C01"
    evidence_ref: "example-evidence/with-constraints/quality.md"
  STAKEHOLDER-RELEASE-OWNER:
    role: "Release Owner"
    status: "signed"
    date: "2026-05-21"
    scope: "Release readiness for this candidate with EXAMPLE-C01"
    evidence_ref: "example-evidence/with-constraints/release-owner.md"
  STAKEHOLDER-ACCESSIBILITY:
    role: "Accessibility/Stakeholder"
    status: "signed"
    date: "2026-05-21"
    scope: "Release readiness for this candidate with EXAMPLE-C01"
    evidence_ref: "example-evidence/with-constraints/accessibility.md"
sanitization_status: "passed"
artifact_sanitization_status:
  EV-CONSTRAINTS-PACK:
    status: "passed"
    redaction: "clean"
  EV-CONSTRAINTS-APPROVAL:
    status: "passed"
    redaction: "clean"
```

## Automated Evidence

Playwright keeps the HTML report, JUnit output, screenshots, visual diffs, traces/videos on failure, and bounded axe summaries under `tests/e2e/playwright-report/` and `tests/e2e/test-results/`.

Axe summaries include route, rule id, impact, help URL, bounded selectors, and truncation markers. They must not include full DOM dumps, cookies, tokens, local machine paths, or environment secrets.

## Temporary Axe Suppressions

Suppressions must be scoped. Blanket page-level exclusions or broad rule disables are not allowed.

Each suppression must name:

- Specimen route
- WCAG or axe rule id
- Selector
- Rationale
- Owner
- Expiry or review date
- Linked story or issue
- Evidence that the issue is third-party or intentionally deferred

## Visual Baseline Changes

Use `npm run test:e2e:visual:update` locally to intentionally update the six v1 baselines: Light/Dark x Compact/Comfortable/Roomy.

When baselines change, include a rationale paragraph plus before/after screenshot artifacts or links. CI never regenerates baselines, suppressions, or specimen manifest entries automatically.

## Named CI Evidence Follow-Ups

When local browser execution is blocked, the story or retrospective must name the exact command, local
result, blocker timing, fallback evidence, CI owner, CI lane, and artifact path expected to close the
evidence gap. A generic "Playwright is socket-blocked locally" note is not enough for promotion when the
story changes visual, hover/focus, touch, or screenshot-baseline behavior. If browser assertions did not
run, local typecheck, bUnit, or direct xUnit evidence is fallback evidence only; CI remains authoritative
for the browser/a11y/visual gate.

| ID | Source | Lane | Owner | Closure evidence |
| --- | --- | --- | --- | --- |
| E8-CI-1 | Story 8.1 review | Windows visual baseline update lane | QA Engineer | Updated win32 visual baselines or explicit non-update decision. |
| E8-CI-2 | Story 8.3 review | Shell chrome Playwright lane | QA Engineer | Browser assertion for custom-logo non-decorative branch or documented supersession by bUnit pin. |
| E8-CI-3 | Story 8.7 review | Status icon tooltip/touch browser lane | QA Engineer | Playwright browser run with the hasTouch-scoped test passing. |
