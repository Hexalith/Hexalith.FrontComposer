---
title: 'DW-1849 Align package filenames with NuGet'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A local candidate version can contain SemVer build metadata, but NuGet omits that metadata from both archive filenames. Preparation and verification try to open filenames with the full version and reject otherwise valid output.

**Approach:** Use the emitted version exclusively for archive lookup and evidence paths. Keep exact full version checks for both nuspecs, assembly informational versions, and the sealed local release coordinate. Reject build metadata before publish-capable preparation or push, consistent with the adopted AD-19 publication contract. Do not edit the workflows or relax the AD-19 verifier.

</frozen-after-approval>

## Implementation Notes

- `dotnet pack` under SDK 11.0.100 emitted `4.2.0-review.fixture.nupkg` and `4.2.0-review.fixture.snupkg` for a disposable package. Both root nuspecs contained the full `4.2.0-review.fixture+build.7` version.
- The pack inventory, legacy preparation, C# verifier, and evidence manifest agree on the filename projection. Production preparation and push reject this coordinate before any action. AD-19 itself was not changed.
- `run-with-temp python3 -m unittest tests.eng.test_release_prepublish tests.eng.test_release_evidence_v2 tests.eng.test_pack_release_packages tests.eng.test_publication_candidate` passed 176 tests. The exact final C# verifier fixture also passed on its own. Direct publish-capable prepare and publish probes both exited 1 before artifacts or network work.
- A second SDK 11.0.100 scratch probe of the MSBuild informational-version target confirmed an existing metadata segment gets the source revision appended after a dot. The post-review combined suite passed 176 tests, including the C# verifier fixture with the actual SDK suffix and a non-revision suffix negative. The final direct manifest fixture rerun passed, covering incorrect build metadata independently in both archive types. No hosted release or push ran.

## Review Triage Log

- Medium, fixed. The original docs made an authenticated legacy preparation look like an ordinary local command. They now demonstrate standalone packing and separately explain the unchanged exact-source requirements.
- Medium, fixed. An arbitrary dotted suffix on the full informational version could be mistaken for SDK-added revision metadata. A real SDK probe established the appended form and the verifier now restricts it to the lowercase full Git revision shape.
- Medium, fixed. Direct `prepare-manifest` could consume archive hashes under the correct normalized paths but seal a different build metadata variant without the C# verifier. It now checks the digest and exact embedded nuspec identity for both local archive types before evidence preparation succeeds.
