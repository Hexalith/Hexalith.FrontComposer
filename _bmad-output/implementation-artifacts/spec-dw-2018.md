---
title: 'DW-2018 Preserve browser download failures during cleanup'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Browser-download operation cleanup can time out after an admission or transfer failure. Module disposal is already guaranteed, but the cleanup exception currently replaces the earlier failure visible to the adopter.

**Approach:** Give an earlier transfer failure or cancellation precedence over subsequent nonfatal cleanup and disposal failures. Still attempt operation cleanup and module disposal, keep caller stream ownership, and surface a cleanup timeout when it is the first failure.

</frozen-after-approval>

## Implementation Notes

- Track transfer and cleanup completion so a subsequent nonfatal teardown failure cannot overwrite the original failing phase. Continue to attempt cleanup and dispose exactly once. Disconnection remains benign, and a standalone cleanup timeout or disposal failure still reaches the adopter.
- Retain the caller's cancellation token and stream ownership. Shared fatal-exception filters protect the teardown catches, raising the governance pin from 93 to 97.
- An isolated exact-source probe returned the cleanup timeout on the baseline and the original transfer failure on the changed code. Both paths attempted cleanup and disposal once without closing the stream.
- Release Shell test project build succeeded with zero warnings and errors. The direct xUnit download-service and fatal-guard governance classes passed all 29 cases.

## Review Triage Log

- Verification gap, fixed. A standalone disposal fault after successful transfer and cleanup still reaches the adopter.
- Low, no extra test needed. Admission uses the same finally as transfer, with existing cancellation coverage at admission. The cancellation and disposal cases independently exercise the common precedence filter.
