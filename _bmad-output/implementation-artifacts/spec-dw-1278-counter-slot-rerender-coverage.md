---
title: 'DW-1278 verify Counter field-slot rerenders'
type: 'chore'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Counter sample covers a localized slot label and the explicit density fallback across renders, but does not check the localized count itself across cultures or prove the generated slot receives a changed render context and parent row.

**Approach:** Extend the sample’s existing locale test to check the count format. Exercise a live generated Counter view across a same-scope read-only/context change and a refresh of the same row. Assert current slot metadata and visible output while retaining existing density coverage. Do not change production behavior.

</frozen-after-approval>

## Implementation Notes

- Extend the existing four locale transitions to check the localized badge number as well as the field label and the explicit timestamp label.
- Mount the generated grid with the real Counter Count slot and a live render-context cascade. Verify that changing render mode and read-only state does not remount the slot, then refresh the existing row and assert the fresh parent and badge count reach the slot.
- Keep the existing Counter page test for a comfortable → compact → comfortable density sequence. Compact density renders the generated fallback without changing the Count value.
- In a `run-with-temp` job, built `Hexalith.FrontComposer.Shell.Tests.csproj` in Debug with `-m:1 -p:ArtifactsPath="$TMPDIR/artifacts"` (zero warnings or errors). Copied the unmodified solution marker and `samples/Counter/Counter.Web/Program.cs` under the temporary root for the existing source-inspection fixture, then ran the built test DLL with `-class Hexalith.FrontComposer.Shell.Tests.Generated.CounterStoryVerificationTests`. All 46 tests passed.
- After review, the same isolated Debug build passed without warnings or errors and all 47 class cases passed.

## Review Triage Log

- Medium, fixed: one rerender pairs French UI labels with German number formatting so a badge that incorrectly uses UI culture cannot pass.
- Low, fixed: the one-row same-key refresh keeps the grid key and row item key unchanged and retains the actual Count slot instance in this fixture. The assertion is confined to this path and does not assume continuity across virtualization removal or density remount.
- Low, fixed: the one-row fixture now requires exactly one Count slot component and one rendered badge after every step.
