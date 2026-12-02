---
title: 'DW-1290'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Level 2 projection templates already support an optional role discriminator, but collisions and the difference between an omitted role and explicit `ActionQueue` are not tested through the generated consumer.

**Approach:** Preserve the existing attribute, manifest, and registry shape. Pin distinct any-role and exact-role keys, isolate duplicate exact-role descriptors, and exercise the generated ActionQueue view with both the manifest and the runtime registry.

</frozen-after-approval>

## Implementation Notes

The existing two-argument marker remains an any-role fallback. An explicitly assigned enum value is recognized by named-argument presence, including `ActionQueue` at zero.

Generator tests verify that omitted and explicit zero roles both emit, and that two explicit zero roles suppress only their own manifest key. The registry test verifies an ambiguous exact match does not fall back, while a different role still resolves the any-role descriptor. The bUnit test registers real generated descriptors and renders the generated ActionQueue view through both exact selection and duplicate fallback. The confirmed runtime contract now distinguishes these cases explicitly.

Debug builds of SourceTools.Tests and Shell.Tests passed with zero warnings and errors. The focused SourceTools fixtures passed 17/17 and the focused Shell fixtures passed 14/14.

## Review Triage Log

- Medium, patched: separated build-time HFC1037 suppression from fail-closed runtime ambiguity. An excluded exact marker is not a runtime ambiguous entry.
- Medium, patched: the generated consumer test now requires its real any-role manifest entry to resolve for a different role in both cases.
- Low, patched: inspect descriptor argument syntax independently of incidental casting and formatting, and assert HFC1037 error severity and the colliding projection, role, and templates.
- Low, patched: refreshed related contract source evidence and linked the three new controls.
