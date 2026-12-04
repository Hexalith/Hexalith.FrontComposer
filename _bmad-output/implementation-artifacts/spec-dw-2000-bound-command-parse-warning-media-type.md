---
title: 'DW-2000 Bound command response parse-warning media type'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** EventStore's accepted-command response parse warning (event 5602) logs the response's media type verbatim. Vendor-specific subtypes can contain provider or request details.

**Approach:** Keep the existing warning and its structured field names, but emit only a canonical common type or a fixed sentinel for missing or unrecognized values. Verify the warning through real command dispatch without changing acceptance or correlation recovery.

</frozen-after-approval>

## Implementation Notes

- Retained event 5602, its warning level, and the `ContentType` field. Case-insensitively normalize four known media types and use `absent` or `other` otherwise. Do not retain arbitrary vendor `+json` subtypes or header parameters.
- Added real dispatch and structured-log coverage for the four known types, two private subtypes, and a missing header. Assert accepted status, absent correlation, and no leakage of response markers or tenant/user details.
- Documented the bounded values in the diagnostics reference. No transport, acceptance, recovery, or result contract changed.

## Review Triage Log

- Clarified that event 5602 describes a single accepted response, including invalid correlation shapes, and does not rule out later correlation recovery.
- Seven HTTP dispatch cases verify the bounded structured field, redaction of upstream media subtypes and parameters, and unchanged acceptance. The combined 116-test EventStore run and focused docs validation passed.
