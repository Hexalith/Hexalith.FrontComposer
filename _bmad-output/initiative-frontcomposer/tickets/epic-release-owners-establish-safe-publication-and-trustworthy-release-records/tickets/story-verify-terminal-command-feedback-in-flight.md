---
id: 29
type: "story"
title: "Verify terminal command feedback in flight"
parent: "epic-release-owners-establish-safe-publication-and-trustworthy-release-records"
covers: ["R5"]
context: ["_bmad-output/initiative-frontcomposer/ux-frontcomposer/ux-frontcomposer.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/DESIGN.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/EXPERIENCE.md", "_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md", "_bmad-output/initiative-frontcomposer/review-oi-16-story-17-24.md", "_bmad-output/initiative-frontcomposer/deferred-work.md", "_bmad-output/initiative-frontcomposer/ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html"]
after: [26, 28]
refined: true
hitl: true
risk: "high"
---

# Verify terminal command feedback in flight

## Description

QA and Framework verify five outcomes on a mounted command and correct lost instructions. Reuse 17.26 observation checks and the specimen updated in 17.28.

Five keyed terminal samples mounted with text but no matching NVDA record at either zoom. This is an unverified High risk. Successful Create and zero-field rejection covered different paths.

## Requirements

- **R5** — When a mounted operation reaches its first terminal outcome, the command surface shall deliver the complete eligible instruction once.
- **R5** — When an idempotent confirmation supplies nonblank custom text, the surface shall announce that text once.
- **R5** — If a terminal observation repeats, then the surface shall suppress replay.
- **R5** — When client validation identifies a field error, the form shall focus one complete non-live AM-18 summary per attempt.
- **R5** — When a server rejection maps to fields, the form shall focus one complete non-live AM-19 summary per operation.
- **R5** — If a rejection maps to fields, then the form shall suppress AM-14 through dismissal.
- **R5** — If a pre-deadline outcome removes focused Start over, then the form shall preserve keyboard focus within the surviving command context.
- **R5** — When an unmapped rejection appears, the form shall keep the first recovery action next in tab order.

## Invariants & Boundaries

Exercise real in-flight transitions before assigning cause. Preserve specimen controls as comparison evidence. Correct reproduced application defects with a failing regression first. Keep native delivery unverified until the replacement run.

## Verification

| Case | Input | Expected result | Method |
| --- | --- | --- | --- |
| Mounted transitions | Submit into an existing owner. Deliver Confirmed, unmapped Rejected, IdempotentConfirmed, NeedsReview and Warning separately. Compare fixed mounts separately at both zooms. | Exact localized AM-13/14/13/15/16 respectively, one write and one full NVDA record per eligible outcome. Check default, blank and custom idempotent messages. Report an uninduced state as unverified. | bUnit, Playwright and native |
| Progress | Cross 249/250 ms with AM-10/11/12, terminal arrival, duplicate and conflicting results. Submit twice while another command runs. | Only last eligible progress survives. First terminal wins immediately. One AM-20 per blocked attempt, focus stays put, original command alone completes. | Fake clock and native keyboard |
| Recovery | Focus Start over before confirmation, rejection, warning or needs-review. Repeat with a later user move. | Record policy, surviving target, values, ring and next Tab per outcome. No body landing or stolen focus. For unmapped rejection (FM-08/VR-03), retain lifecycle focus and reach the first recovery action with Tab. For mapped rejection (VR-02), prioritize the AM-19 summary. | Keyboard regression |
| Validation | Submit blank Create Counter twice at 1280, 900 and 320 px. Observe the whole form including transient field alerts before focus through idle. | Each complete count and field instruction precedes Tab. Link reaches Counter key, then Tab reaches Initial Value. No live alert, duplicate or fragment. Record any overlap with Tab. | Whole-form observer and native speech |
| Mapped rejection | Submit Batch Increment with Amount 3 and Note OI16. Follow the link and reach Dismiss entirely by keyboard. Observe both summary and live logs through return, next Tab and at least 3 s of settled idle. | One complete mapped instruction. Amount keeps 3 and its error. Tab reaches Note with OI16. Zero AM-14 or additional rejection. | Browser and native keys |
| Zero fields | Trigger validation and returned rejection separately, replay each and idle beyond 3 s. | One complete polite outcome per attempt. Run keeps focus, Tab reaches Idle. Repeats stay silent. | Status and speech trace |

Verify: Induce each outcome after submission at both zooms. Verify terminal speech, keyboard recovery, complete validation and silence through mapped dismissal.

## References

- [Epic 17 requirements R5](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#requirements) and [review and evidence rules](../epic-release-owners-establish-safe-publication-and-trustworthy-release-records.md#notes)
- [Announcement matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-am-1---announcement-matrix)
- [Accessibility matrix](../../../ux-frontcomposer/ux-frontcomposer.md#ux-ae-1---responsive-and-accessibility-evidence-matrix)
- [Design](../../../ux-frontcomposer-2026-09-09/DESIGN.md)
- [Interaction contract](../../../ux-frontcomposer-2026-09-09/EXPERIENCE.md#command-authorization-validation-and-lifecycle)
- [Shell boundaries](../../../architecture-frontcomposer/architecture-frontcomposer.md#shell-sublayers)
- [17.24 native report](../../../review-oi-16-story-17-24.md)
- [Deferred work](../../../deferred-work.md)
- [Command lifecycle](../../../ux-frontcomposer-2026-09-09/mockups/key-command-lifecycle.html)

## Notes

High risk because terminal decisions can be lost. Independently match each terminal event to the original operation and owner across a rerender.

- 2026-12-24 — 17.32 returned the [unheld focus failures](story-review-the-integrated-accessibility-corrections.md#2-in-flight-command-focus). Keep the passing Hide expiry and held rejection controls. Establish the keyboard sequence at removal before assigning cause.
- 2026-12-26 — The [revised observer](story-verify-terminal-command-feedback-in-flight-result.md#reproduction-and-diagnosis) verified keyboard timing across all five outcomes without a Shell change. The [integrated run](story-review-the-integrated-accessibility-corrections-result.md#26-december-2026-verification) confirmed that the focus checks pass. Keep this story in review. Native speech and browse-mode focus remain for 17.33.
