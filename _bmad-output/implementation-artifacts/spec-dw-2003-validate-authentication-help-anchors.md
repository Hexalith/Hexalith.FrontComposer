---
title: 'DW-2003 Validate authentication help anchors with digits and punctuation'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The authentication guide's governance test silently ignores validator fragments and headings with digits or punctuation. Broken guidance can pass the check.

**Approach:** Read the fragment literals from C# syntax and compare them with slugs for the guide's Markdown headings. Cover digit-bearing help references and punctuation-bearing headings, and prove that a missing digit-bearing target is reported. Do not change runtime diagnostics or guide URLs.

</frozen-after-approval>

## Implementation Notes

- Read actual validator help arguments through Roslyn. Discover each helper's `docsAnchor` parameter position and handle positional and named arguments. Check complete decoded fragments, reject a missing marker explicitly, and leave direct helper-to-helper forwarding to the checked caller.
- Recognize the guide's basic visible ATX headings without claiming full GitHub renderer parity. Skip fenced examples and HTML comments, use the labels of ordinary inline links, retain digits, hyphens, and underscores, and reject unsupported link syntax explicitly.
- Coverage includes four supported heading forms, missing targets hidden in fenced examples and HTML comments, and malformed positional and named helper arguments. The main test still validates the live production source and authentication guide without editing either.
- Heading rules reference [GitHub section links](https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax#section-links).

## Review Triage Log

- Patched three review gaps: inspect actual help arguments even without a hash prefix, exclude hidden comment and fenced headings, and use visible inline-link labels for the supported Markdown subset.
- The Release SourceTools test project built with 0 warnings and 0 errors. All nine focused cases passed, including validation of the real production links and guide.
