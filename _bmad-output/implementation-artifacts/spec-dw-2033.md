---
title: 'DW-2033 Hide orphan flyouts when all entries are policy-hidden'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="DW-2033 delegated implementation">

## Intent

**Problem:** A navigation context with registered entries but no manifest exposes an empty flyout trigger and tooltip when every entry is hidden by its authorization policy.

**Approach:** Wrap the orphan flyout and its tooltip in the existing authorization gate. Show the flyout when any entry is visible, including authorized disabled entries that explain why a destination is unavailable. Preserve the individual policy checks, direct navigation only for a sole ungated enabled destination, and the behavior of mixed lists and manifest-backed navigation.

</frozen-after-approval>

## Implementation Notes

- `FrontComposerNavigation.razor` reuses `FcAnyAuthorized` for the orphan menu and tooltip. The gate is keyed by bounded context, and its inputs follow item visibility rather than navigability so disabled items with explanations still count. Individual `AuthorizeView` checks, the manifest path, and the ungated single-destination shortcut stay unchanged.
- `FrontComposerNavigationNavEntryTests` checks hidden markup for an authenticated operator lacking the required policy, a grant and revocation without replacing the mounted navigation, authorized disabled reasons, the exact menu-open interop arguments without navigation, one authorized entry after a denied entry, and mixed gated and ungated lists.
- Before the implementation, both denied-only controls failed because the orphan trigger and menu were present. The mixed-list controls passed unchanged.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1` passed (no warnings or errors). The Release xUnit runner passed all 81 tests across `FrontComposerNavigationTests`, `FrontComposerNavigationNavEntryTests`, `FrontComposerNavigationCapabilityBadgeTests` and `FcAnyAuthorizedTests`. The latter continues to cover stale asynchronous policy decisions. `git diff --check` passed.

## Review Triage Log

- Medium, patched: Mounted navigation tests cover a different-policy authenticated operator and a grant and revoke transition.
- Medium, patched: A denied first policy and granted second policy renders only the authorized entry.
- Low, patched: Clicking the gated trigger calls openMenu with its expected anchors and does not change the route.
- Maybe-false, deferred: The shared group gate and item views evaluate separately. A deliberately delayed nested policy handler would settle whether a temporarily empty flyout is observable.
