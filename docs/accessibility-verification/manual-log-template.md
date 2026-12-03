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
- Date:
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
- Sanitization status:
- Evidence attachment paths or links:

## Environment mapping

For each `completed` row, keep `evidence_id` and the structured `environment` as sibling fields in the evidence record. The canonical gate row cites that candidate-scoped `evidence_id`. Replace the placeholders with the values from the actual test.

```yaml
evidence_id: "<evidence ID>"
environment:
  os: "<operating system>"
  browser: "<browser name and version>"
  at: "<assistive technology name>"
  at_version: "<assistive technology version>"
```

Keep all four environment keys. When the check uses assistive technology, populate both `at` and `at_version`. A manual screen-reader check requires both values and cannot use `null`. For a real-device check that did not use assistive technology, set both `at` and `at_version` to YAML `null`, as in this example.

```yaml
evidence_id: "<evidence ID>"
environment:
  os: "<device operating system>"
  browser: "<browser name and version>"
  at: null
  at_version: null
```

## Delegation or Proxy Sign-off

If any approval recorded in this log is provided through a delegate or proxy, the following fields are required (otherwise the sign-off is treated as missing per AC34/D19):

- Delegating principal (the canonical role being represented):
- Delegate or proxy identity:
- Delegation authority (auditable reference proving the delegation was granted):
- Delegation scope (specific approvals or gates covered):
- Delegation expiration:
- Approving role:

## Notes

The gate ID identifies what is checked and stays the same when the gate is rerun. The evidence ID identifies a dated verification record and must be unique within the bound release candidate. Give a rerun its own ID, even when it covers the same gate. For example, `AT-NVDA-FIREFOX` is a gate ID and `EV-NVDA-FIREFOX-YYYY-MM-DD-01` is an illustrative evidence ID. When referring to the record outside its pack, include both its evidence ID and the immutable candidate reference. Keep attachment paths or links separate.

In the pack, cite the chosen `evidence_id` from the single canonical gate row. Keep earlier records in the evidence manifest without adding another canonical row for the same gate.

Record observed announcement quality, keyboard reachability, focus visibility, and unresolved issues. Do not mark a combination as passed unless it was manually exercised.

If the gate was not exercised, do not leave the row blank and do not mark pass. Classify it as `not performed`, `blocked`, `accepted v1 constraint`, or `post-v1 roadmap` with the per-status required fields filled in.

Do not include raw screen-reader transcripts, personal data, tenant/user values, secrets, local absolute paths, cookies, full DOM dumps, command payloads, or unbounded logs.
