---
title: 'DW-2012 Name the shell main landmark on module and aggregate list pages'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A module landing page or an aggregate list page leaves the shell `main` landmark unnamed even when the page presents a visible title.

**Approach:** Use the existing `FcContentLabel` marker to name the interactive landmark from the route heading. Point to a visible heading id when available, use the displayed heading text when an aggregate list omits the id, and preserve the shell default when no heading is visible. Preserve route focus, tab navigation, and the optional aggregate list heading id.

</frozen-after-approval>

## Implementation Notes

- The module landing page gives its existing localized `FcPageHeader` a stable internal id and references that heading with `FcContentLabel`. The aggregate list reuses its caller-supplied `HeadingId`, falls back to the displayed `Heading` as a literal label, and removes its marker when the heading is blank. The default focus target and tab markup remain unchanged.
- The page-pattern reference describes interactive naming and documents that the components already supply the route's single label marker. Integrated Shell tests verify the module heading reference and focusability, the two aggregate list naming paths, and recovery of the shell fallback when a heading stops rendering.
- A focused Release build succeeded with zero warnings and errors. The three Shell landmark, aggregate list, and route focus test classes passed 40/40. `run-with-temp pwsh -NoProfile -File eng/validate-docs.ps1 -SkipDocFx -SkipSnippetBuild` and the scoped Git whitespace check passed.
- After review, the automatic page marker uses a separate owner-checked coordinator slot. One explicit adopter marker retains priority and independent disposal; built-in labels outrank only the static shell fallback. The internal marker is rendered through a typed fragment, retaining the existing public component surface. The component inventory and both references now distinguish explicit names from defaults.
- The module landing page resolves the display title once and falls back to the registered module display name or bounded context when localization is blank, so the landmark always references a rendered heading. Added blank translation, explicit override, same-shell replacement, and stale-owner disposal regressions.
- The post-review Release build succeeded with zero warnings and errors, all 45 focused Shell tests passed, and the documentation validator passed again.

## Review Triage Log

- Patched: blank module translations fall back to a visible manifest title, so the label reference is never dangling.
- Patched: owned automatic labels defer to explicit adopter markers without clearing a successor when disposed.
- Patched: same-shell route transitions, translation paths, and precedence now have focused coverage.
