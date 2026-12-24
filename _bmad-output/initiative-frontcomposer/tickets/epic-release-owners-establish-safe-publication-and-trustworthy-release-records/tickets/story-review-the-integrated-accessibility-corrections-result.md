---
title: "Local corrections from the integrated accessibility review"
ticket: "17.32"
status: in-progress
interactive: true
review: medium
baseline_revision: "8d465f30b33fe77e21a8948b430c13735efa2045"
---

The patch pass starts from main with Builds 7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73. The earlier review and plan identify a separate frozen pair. The hold on 17.33 remains in effect.

## Progress

- Replaying the inherited reconnect configuration and the generated grid failures.
- Pending medium controls, concurrent Release and complete browser checks.

## Interim evidence

- F43 reproduced at the hidden check in both Chromium profiles under the hosted 30,000 ms environment. The dedicated host now binds 3,000 ms. The focused run passed 12/12 across Chromium, Firefox and WebKit, including F41 short-duration controls and F28 nested alerts.
- F1, F2, F12, F14, F17 and F22 failed on the original generated view (6 failures, 5 passes). Firefox reproduced F4 at both widths, both F5 and F6 controls for both actions, and F20.
- F47 remains with the CLI, governance, telemetry and palette owners. The [original parallel run](../../../review-oi-16-story-17-32-recheck.md#delta-finding-register) recorded 9,310 passes and ten failures. CLI aborted with exit 134 after 295/393, leaving 98 unexecuted. Migration and seven mutation metadata checks encountered child process and runtime startup problems. Correlation logging measured 5,024 B against 4,096 B. The palette saw completion 2 during the third query. The original serial replay cannot establish the concurrent cause.
- F42 failed when a 100 ms renderer hold left the second completion visible. Repeating the same hold with the new pending waits and history assertions passed, then all 28 palette tests passed.
- F28 passed all 63 observer cases including nested live owners. F40 passed six cases, F45 passed three forced remounts with intercepted popups and F46 passed three disposal cases. F41 and F44 showed additional failures when delaying the worker past the poll, expiry and degraded boundaries. Those controls are still being verified.
- Focused verification passed 143 Shell and 126 generator cases. All 39 filter and focus browser cases passed after checking the actual returned row, surviving remeasurement and retaining the later focus. Review identified additional background and offscreen cases for correction.
