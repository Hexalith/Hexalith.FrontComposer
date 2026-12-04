---
title: 'DW-1996 propagate fatal Counter subscriber failures'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Counter's circuit-local catch-up channel swallows all subscriber exceptions, even those the Shell recognizes as process-fatal.

**Approach:** Apply the existing fatal exception policy to catch-up delivery. Preserve isolation and continued delivery for ordinary subscriber failures, but propagate a fatal exception without invoking later subscribers. Share the policy without adding a public API.

</frozen-after-approval>

## Implementation Notes

- Compile the Shell's existing internal exception classifier into the sample under the sample namespace. This keeps both runtime and sample on the same taxonomy without granting access to Shell internals or shipping new package dependencies.
- The sample's catch filter preserves ordinary-failure isolation. Focused tests cover a direct synthetic fatal fault, a fatal fault nested behind an ordinary cause inside an aggregate, and the existing ordinary-failure case.
- The Debug Shell.Tests build compiled Counter.Web and all other dependencies without warnings or errors. The test reuses the established synthetic exception fixture rather than weakening analyzer rules.
- Direct xUnit execution passed the three Counter catch-up subscriber cases and all 20 classifier and fatal-exception governance cases.
- The review follow-up keeps the sample symbol local to Counter.Web while appending it to caller-provided constants. It also exercises both create and update confirmations. A fatal failure escapes the channel callback to its caller; it does not retroactively fail an asynchronous dispatch task that already completed.
- After review, normal Debug Shell.Tests and a separate Counter.Web rebuild with `-p:DefineConstants=DEBUG -p:BuildProjectReferences=false` both passed with zero warnings and errors. MSBuild evaluation included the linked-source symbol both by default and with a distinct caller-provided symbol.
- The rerun passed five Counter catch-up subscriber cases and all 20 classifier and governance cases.

## Review Triage Log

- Medium, fixed: project-local DefineConstants retain caller-provided constants and add the required sample symbol, with an overridden build verified.
- Medium, fixed: synthetic fatal propagation is verified across distinct create and update confirmations.
- Low, fixed: documented the callback boundary and that a completed dispatch result is not retroactively failed.
