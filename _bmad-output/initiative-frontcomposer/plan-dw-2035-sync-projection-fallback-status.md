---
title: 'DW-2035 Synchronize projection status with fallback option changes'
type: bugfix
ticket: ''
created: '2026-12-15'
status: built
baseline_revision: 'db45283a7deb673f1cab0d17a694a95e4de71318'
route: full
route_source: pinned
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: [CONTRIBUTING.md, .editorconfig, .gitattributes, Directory.Build.props, references/Hexalith.AI.Tools/hexalith-llm-instructions.md, references/Hexalith.AI.Tools/hexalith-ux-instructions.md]
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

The projection fallback poller starts or stops in response to live Shell option changes, but a disconnected user's banner and announcement can still describe the previous mode. Sync status when the monitor crosses between an enabled interval and zero without a connection transition. Success is an already-rendered disconnected component following an option-only change in both directions.

## Boundaries & Constraints

**Always.** Preserve real connection state and epochs, localized status, offline precedence, native browser handoff, and once-per-connection-epoch terminal announcement. Keep status updates on the Blazor renderer dispatcher and remove the monitor subscription at disposal. A positive-to-positive change keeps the same effective status. Preserve existing behavior during Connecting/Connected/Reconnecting.

## I/O & Edge-Case Matrix

| Scenario | Input | Expected behavior |
| --- | --- | --- |
| Disable polling while disconnected | Positive interval becomes zero | Terminal copy replaces polling copy. A stale queued fallback message does not overwrite the terminal announcement. |
| Enable polling while disconnected | Zero becomes positive | Polling copy and the active fallback presentation return without a hub event. |
| Repeated changes | Positive/zero toggles within the same connection epoch | The live presentation follows the latest value and AM-32 is delivered at most once in that epoch. |
| Offline or disposed | A change is published while offline or after disposal | The offline message keeps precedence. Disposed components receive no updates. |

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Shell/Components/EventStore/FcProjectionConnectionStatus.razor.cs` reads live options when computing copy, subscribes to connection and reconciliation, and owns announcement cancellation. Add a scoped monitor subscription and use one coherent decision for render and announcement state.
- `src/Hexalith.FrontComposer.Shell/Components/EventStore/FcProjectionConnectionStatus.razor` mounts terminal markup and passes the terminal epoch to the native browser layer. `src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-connectivity.js` already tracks spoken terminal epochs and reacts to markup changes.
- `src/Hexalith.FrontComposer.Shell/Services/Announcements/SurfaceAnnouncementCoordinator.cs` deduplicates identity within a group and closes terminal groups. Preserve terminal deduplication separately from fallback transitions and cancel obsolete pending groups.
- `tests/Hexalith.FrontComposer.Shell.Tests/Components/EventStore/FcProjectionConnectionStatusTests.cs` owns existing status, locale, browser, and teardown checks. Reuse an observable options-monitor fixture or configure the real binder.

## Tasks & Acceptance

- [x] Track the effective polling mode and synchronize disconnected presentation after option notifications without touching connection state.
- [x] Keep live-region ownership and deduplication correct across option-only updates, browser offline, and reconnect.
- [x] Prove both changes, repeated toggles, unchanged connection epoch, browser precedence, and subscription teardown using the component's normal lifecycle.

## Implementation Notes

The parent handles ledger status, CA1707 test identifiers, and the scoped commit. Keep Git and other tracked changes untouched. Use `run-with-temp` for focused builds and tests. The parent completed an isolated baseline Aspire check. Preserve Story 17.18 changes at `8ac2fb1c` and any other concurrent change outside this item. Build in an isolated copy of the exact baseline with only the files for this plan overlaid so concurrent Shell work cannot affect the checks. Blazor documents `InvokeAsync` and removing notification callbacks on disposal at https://learn.microsoft.com/aspnet/core/blazor/components/synchronization-context.

The review of DW-1182 is finishing independently in the shared banner file. Implement and verify this item in a disposable `run-with-temp` clone of the exact baseline above. Export the complete patch, relative to repository root, to `artifacts/deferred-sweep-20261215/DW-2035-implementation.patch` as a useful result. Leave the live source files and shared Git index untouched. The parent will apply that patch after the DW-1182 commit and verify the combination. Structure modifications around the connection and options handlers so the tested recovery-epoch guard in the reconciliation callback can merge cleanly.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| Medium | Patch | The browser now clears obsolete fallback text when the already-announced terminal marker and cancellation revision return together. A Chromium regression covers both attributes arriving in one DOM update in the same epoch. |
| Medium | Patch | Same-epoch terminal re-entry cancels pending reconnect or fallback speech even when options are unchanged. The component regression advances fake time after Disconnected → Reconnecting → Disconnected and checks that AM-05 does not escape. |
| Low | Patch | Native callbacks short-circuit after disposal, with the dispatcher also checking in-flight callbacks. The new tests use Async suffixes and Allman braces. |

Before review, the isolated options patch passed 262 focused tests and the combined checkout after DW-1182 and DW-1241 passed all 109 focused component, coordinator, driver and reconnect tests. After review, the isolated Release build completed with zero warnings and errors, all 37 status component tests passed, and the focused Chromium case passed under Node 24.

## Design Notes

The coordinator delivers a terminal announcement immediately and retains delivered identities when a group is canceled. Use a disconnected-mode transition identity for a genuinely restored fallback and preserve the stable terminal epoch. If bounded announcement-group cleanup can discard terminal history within one epoch, keep the minimal component-level epoch needed for the once-per-epoch guarantee. Native browser announcement history remains separate. Apply the latest effective options on the dispatcher and let authoritative connection and browser state govern the visible status.

## Verification

- Build `tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj` in Release. Run `FcProjectionConnectionStatusTests`, `SurfaceAnnouncementCoordinatorTests`, and the focused projection fallback polling tests with `DiffEngine_Disabled=true`.
- Run browser or JS connectivity checks if changing the native connectivity contract.
- Run the C# test identifier inventory after the parent has staged the intended test changes, if declarations changed.
