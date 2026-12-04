---
title: 'DW-1857 Constrain non-owning commit dispositions'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A reason in mutable story prose can classify a nonmatching commit as shared or process even if it changed the story's listed files, masking an unattributed delivery.

**Approach:** Require new non-owning declarations to have no raw File List overlap. Replay existing declarations only from an exact, code-pinned historical artifact with the same story identity, baseline, declaration, and no expanded overlap. Keep matching/interleaved handling, bootstrap authorization, and ownership unchanged.

</frozen-after-approval>

## Implementation Notes

- Consult the immutable record only when an ordinary non-owning declaration would suppress a raw overlap. Exclusions cannot turn an unauthorized overlap into an authorized shared or process disposition.
- Historical rows remain non-owning. Replaying a row requires a canonical matching baseline, the same story artifact and exact declaration, and a raw intersection contained in the archived File List.
- Five focused checks passed, including a real Story 9.7 replay. The full validator suite passed 251 tests with two existing skips for the uninstalled optional story-automator skill.

## Review Triage Log

- Patched: unavailable historical evidence fails closed and reports the full pinned revision for diagnostic replay.
- Verified: exact Story 9.7 history and both ordinary disposition kinds retain the intended classifications without granting ownership.
