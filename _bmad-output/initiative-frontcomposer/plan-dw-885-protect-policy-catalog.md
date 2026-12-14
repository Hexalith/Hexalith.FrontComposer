---
title: 'DW-885 Protect the startup policy catalog'
type: bugfix
ticket: ''
created: '2026-12-14'
status: built
baseline_revision: '3c1f5781c394ec56e04edae8e2619fe5dc7683d1'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [_bmad-output/initiative-frontcomposer/deferred-work.md]
---

<frozen-after-approval reason="human-owned intent">

## Intent

A caller can clear the configured policy list between options resolution and host startup. That turns a strict missing-policy error into an empty-catalog warning.

Capture the configured policy names and strictness after configuration. Later edits must leave startup validation unchanged. Preserve binding, ordinal comparison, whitespace handling and unconfigured catalog behavior.

</frozen-after-approval>

## Implementation Notes

The Shell options pipeline captures the ordinal policy set and strictness after all post-configuration callbacks. The hosted validator consumes that snapshot, while directly supplied options still work without the DI pipeline. Regression tests exercise clearing a list, replacing it, switching off strictness, case sensitivity and whitespace trimming.

## Plan Change Log

## Review Triage Log

Patched one medium issue for direct options and two low issues for the empty-catalog assertion and test naming. Updated the CA1707 inventory for three test methods.

The validator now captures directly supplied options at construction. Added a regression for changes between construction and startup and checked that a valid post-configured catalog produces no warning.

## Verification

Run `FrontComposerAuthorizationPolicyCatalogValidatorTests` with materialized options and post-configuration changes.

Release Shell test build passed. All 13 policy validator cases and the analyzer inventory test passed.
