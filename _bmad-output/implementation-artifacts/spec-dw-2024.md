---
title: 'Let Start over reload its guarded command form'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A modified command form past its abandonment threshold can prevent its lifecycle wrapper’s explicit Start over reload. The wrapper sets a Boolean but navigates before any descendants receive it, and generated full-page forms put the guard above the wrapper.

**Approach:** Let the guard recognize the wrapper’s specific reload attempt in both component compositions. Preserve protection for ordinary and unrelated navigation and preserve the named Boolean cascade for adopter-owned navigation.

</frozen-after-approval>

## Implementation Notes

- Generated FullPage rendering puts the form guard above the wrapper. Custom compositions can put it below. Stable, internal cascades deliver a guard scope in either direction without changing generated code or the public Boolean cascade.
- Blazor forwards the opaque navigation state to the location-changing handler before forcing a full load. Only the owning scope recognizes this state and consumes it once. Unrelated guards and later navigations still protect dirty forms.
- Two baseline tests with a real NavigationLock registered on the test NavigationManager verified the guard blocked Start over in both compositions. The Release shell test build passed with zero warnings and errors, and all 124 focused lifecycle and abandonment tests passed with final coverage for a separately mounted dirty guard and replayed navigation state.

- Review regressions proved mismatched sibling and ancestor guards could consume the initial marker and a prior veto could leave it replayable. Match the wrapper's nonempty command correlation and exact reload marker, keeping it only in the navigation execution context. Separate requests cannot reuse it even if the owner was not invoked. All four added tests failed before this correction.
- Build the recovery target from the same route and query without a fragment. Two further test cases failed before stripping the fragment, then passed with asynchronous location-changing delivery. A Chromium probe confirmed actual new documents for both a named fragment and bare hash while preserving the escaped query.
- Final Release Shell build passed with zero warnings and errors, and all 130 focused lifecycle and abandonment tests passed. Other guards may still block; their existing Leave anyway action remains a distinct navigation.

## Review Triage Log

- Medium, patched: The bypass is available only in the exact restart execution context, including when a prior guard vetoes before the owner can consume it.
- Medium, patched: The correlation check prevents an unrelated sibling from consuming the restart in either registration order.
- Medium, patched: A nonmatching ancestor does not take precedence over a related descendant guard.
- Medium, patched: The forced reload preserves the query while stripping the fragment that caused a same-document navigation. A Chromium probe verified a new document for both fragment shapes.
- Medium, deferred: The pre-existing Leave anyway action retries as ordinary navigation. Preserving a vetoed navigation intent is separate from recognizing and protecting the initial Start over request.
