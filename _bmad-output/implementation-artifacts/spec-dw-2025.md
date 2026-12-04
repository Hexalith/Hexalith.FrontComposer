---
title: 'DW-2025 Preserve named page-effect construction'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Restoring the published six-parameter `LoadPageEffects` constructor removed the optional arguments from its seven-parameter counterpart. A source caller that names an authenticated user-context accessor can no longer omit the clock or localizer.

**Approach:** Restore the named source calls while keeping both existing binary signatures and their behavior. Calls without a context must remain unambiguous. The Shell factory must still activate the context-aware effect even without a registered localizer.

</frozen-after-approval>

## Implementation Notes

- `LoadPageEffects.cs` uses optional metadata with null defaults for the clock and localizer on the seven-parameter constructor. The trailing nullable accessor argument itself stays required, so calls without it still bind to the unchanged six-parameter constructor. The factory and origin checks are unchanged.
- `ShellConstructorCompatibilityTests.cs` exercises the legacy calls, the named context with either or both dependencies omitted, explicit null context, and the factory's fail-closed behavior when the default null context accessor is used.
- A disposable adopter project compiled against the pre-change binary failed on all three abbreviated context calls with CS7036. Against the changed binary the same source compiled with both the default and C# 12 language versions, with zero warnings and errors.
- The Release Shell test project built with zero warnings and errors, and all 25 constructor and load-page integration tests passed.
- Release pack with package validation enabled passed the published 6.3.0 comparison, including the direct net11.0 runtime API check.
- Review follow-through pins both exact reflected signatures, parameter names and optional null defaults. The default-context test proves the loader is never contacted. A controllable clock and distinctive localized copy prove each newly available named-argument form still uses its supplied dependency. The revised Release build passed with zero warnings and errors, and all 27 focused tests passed.

## Review Triage Log

- Medium, patched: Reflected six- and seven-argument signatures pin the optional null defaults and required context metadata.
- Low, patched: Named calls now assert the supplied clock via the measured success duration and the supplied localizer via the schema-failure copy.
- Low, patched: A recording loader verifies that missing context does not admit a scoped read.
