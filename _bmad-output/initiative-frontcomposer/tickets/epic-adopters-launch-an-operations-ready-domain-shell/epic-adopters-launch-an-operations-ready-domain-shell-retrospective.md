---
epic: 12
date: "2026-09-27"
criteria: "declared"
headless: false
---

# Epic 12 Retrospective

## Epic summary

- **Epic:** 12, "Adopters Launch an Operations-Ready Domain Shell". Epic spec: `_bmad-output/initiative-frontcomposer/archive-v6/epics.md:339-345` (summary) and `:3198-3265` (stories and acceptance criteria).
- **Selection:** the user invoked the retro with `12.2`, a story key. It was confirmed interactively as Epic 12.
- **Completeness:** `sprint_status.py detect-epic --epic 12` returned `story_count: 2` and `pending_stories: []`.
- **Stories:**
  - 12.1 (ADOPT-KIT-1) was delivered and is `done`.
  - 12.2 (ADOPT-APP-1, conditional) is `done`, but it was closed as not required on 2026-09-27 and none of its acceptance criteria were exercised (`epics.md:3261`, `sprint-status.yaml:196`).
  - The external dependency EXT-ADOPTER-1 was accepted for G-6 on 2026-09-26.
- **Diff range:** `eed4f8e7^..1169c6a8` covers 22 non-merge commits (`git_evidence.py`: `merge_count: 0`, `merges_measured: 0`). The range is interleaved with Epic 13 and Epic 14 work, so the Epic-12-owned commits were attributed by subject and by the files they touch:

  | Commit | Story | Content |
  | --- | --- | --- |
  | `eed4f8e7` | 12.1 | Spec |
  | `d3f99995` | 12.1 | Kit, runner, tests, guide, `test_adopter_proof.py` CI lane (916 lines added) |
  | `89e2653b` | 12.1 | Review pass 2: 13.1 scope-gate repair, Gate 4a, 25 runner tests |
  | `d7553fb2`, `05d12200`, `39bc8258` | 12.2 | Spec edits bundled with submodule gitlink bumps |
  | `4dcf1c6f` | 12.2 / EXT-ADOPTER-1 | G-6 Product decision, PRD and epics updates |
  | `1169c6a8` | 12.2 | Closure as not required |

  `85acdf6d` (`FcScopeBlocked` summary and EventStore compatibility constructors) names no story. It was not attributed to Epic 12, although it resolves one Epic 12 deferral.
- **Epic-12-owned change volume:**

  | File | Lines added | Lines deleted |
  | --- | --- | --- |
  | `tests/eng/test_adopter_proof.py` | 451 | 28 |
  | `eng/adopter_proof.py` | 331 | 2 |
  | `samples/AdopterProofKit/v1/**` (12 files) | about 230 | 4 |
  | `docs/how-to/adopter-bootstrap-proof.md` | 68 | 4 |
  | `.github/workflows/quality.yml` | 20 | 0 |

  No `src/` file was changed by an Epic-12-attributed commit.
- **Evidence inventory:**

  | Evidence | Status |
  | --- | --- |
  | Epic spec with declared acceptance criteria (`epics.md:3202-3265`) | Available |
  | Epic context (`../../archive-v6/epic-12-context.md`) | Available |
  | Story specs `tickets/story-i-adopt-kit-1-publish-a-deterministic-three-call-adopter-pro-plan.md` and `tickets/story-a-adopt-app-1-conditional-select-a-substitute-adopter-plan.md`, with review triage logs | Available |
  | G-6 Product decision (`../../legacy-evidence/tests/tenants-g6-product-decision-2026-09-26.md`) | Available |
  | Tenants evidence (`references/Hexalith.Tenants/_bmad-output/implementation-artifacts/tests/tenants-bootstrap-acceptance.{md,json}`, Tenants `04f68c60`, reachable from pinned gitlink `a651f1c1`) | Available |
  | Previous retro (`../epic-release-readiness-remediation-program/epic-release-readiness-remediation-program-retrospective.md`) | Available |
  | Session logs | **Not available.** Process lessons come only from the dated implementation notes and triage logs in the two specs. |
- **Out of scope:** the worktree carried an unrelated `references/Hexalith.EventStore` gitlink modification at the start of this retro. It was not touched.

## Findings

Each finding has two dispositions: what to do about this instance (**fix now**, **defer**, or **accept**), and the lesson that would prevent the next one. Findings from the three review lenses were re-checked against their primary sources before being listed. The few that were not re-checked are marked *reported, not re-verified*.

### Aggregate views

- **AV-1 Architecture delta: checked, clean.**
  - Epic 12 changed no `src/` file. It added three things:
    - a standalone package consumer outside `Hexalith.FrontComposer.slnx` (`samples/AdopterProofKit/v1`)
    - a Python runner (`eng/adopter_proof.py`)
    - two CI steps (`.github/workflows/quality.yml:180-181`, `:620-631`)
  - No new project reference, layering violation, or cycle was introduced.
  - The one new coupling is textual: the runner matches Shell-owned markup and diagnostic strings (see VG-2).
- **AV-2 Duplication map.**
  - The fixture's `Program.cs` repeats the Counter sample's bootstrap. **Accept.** Counter replaces the command service, so it cannot serve as the proof (`spec-12-1-i-adopter-proof-kit.md:17`).
  - The duplication that matters is out of tree: the Tenants maintainer forked the runner and fixture to prove G-6 (see SR-1).
- **AV-3 God-class and size growth: checked, clean.** The largest Epic-12-owned files are `tests/eng/test_adopter_proof.py` (451 lines added) and `eng/adopter_proof.py` (331). Both are single-purpose.
- **AV-4 Pattern divergence: checked, clean** for the repository conventions checked:
  - The fixture keeps one C# type per file, has XML docs on public types, and uses CRLF line endings on all 12 files, as `.gitattributes:1` requires.
  - The absolute `source_spec` paths in the Story 12.2 `../../deferred-work.md` entries follow a pre-existing pattern (94 such entries), so they are not an Epic 12 divergence.
- **SR-1 The kit cannot prove the adopter's own domain, and the accepted G-6 run used an uncommitted fork. Accept this instance; fix forward.**
  - The runner hard-codes the kit's `Proof` domain:
    - surfaces: `eng/adopter_proof.py:234-235`
    - fragments and nav tag: `:45-49`
    - command fragment: `:291`
  - The guide explains no substitution step (`docs/how-to/adopter-bootstrap-proof.md:23-37`).
  - The first Tenants run on 2026-09-24 used the kit as shipped and was correctly judged insufficient for G-6, because it rendered `Proof` and not Tenants surfaces (`spec-12-2-select-a-substitute-adopter.md:30`).
  - The accepted 2026-09-25 run did the following (Tenants `tenants-bootstrap-acceptance.md`, "Runtime and method"):
    - replaced the kit's project and assertions
    - mounted the generated components at temporary `/adopter/` routes
    - disabled referenced static web assets and build compression
    - serialized the build
  - None of those steps is documented in the FrontComposer guide. The modified runner and fixture are committed in neither repository: `git ls-files` in Tenants finds only the two evidence files.
  - The `frontcomposer-adopter-proof/v1` result binds package and runtime identity but not the kit's own identity. A modified runner therefore emits a result that cannot be told apart from an unmodified one.
  - The Product Owner reviewed this explicitly and accepted it (`tests/tenants-g6-product-decision-2026-09-26.md:20`), and that decision stands.
  - **Prevention:** the I/O matrix for an adopter-facing kit must include "run with the adopter's own domain", and results must bind the kit's own identity.
  - Sources: adversarial and edge-case lenses, plus retro evidence reading.
- **SR-2 "Three-call path" versus the identity source required since Story 13.1. Fix now (docs); propose a spec reconciliation.**
  - Since `fc680685`, a Shell host without a non-synthetic `IUserContextAccessor` renders only `fc-scope-blocked`. The documented three-call sequence alone therefore shows "Workspace unavailable".
  - The kit injects `ProofUserContextAccessor` in **every** mode, including `empty` (`samples/AdopterProofKit/v1/AdopterProofKit.Web/Program.cs:64`). So `empty_registry_rendered` proves "Quickstart plus identity", not bare Quickstart.
  - The Tenants account nonetheless reports that "Quickstart alone rendered `fc-home-empty-no-microservices`".
  - The adopter guide documents the requirement (`adopter-bootstrap-proof.md:37`). The Shell reference still presents bare `AddHexalithFrontComposerQuickstart()` as sufficient (`docs/reference/components/front-composer-shell.md:51`).
  - The deferral for this (`deferred-work.md:9847`) is still open.
  - PRD SM-1 (`prd.md:608`) and G-6 (`:33`) say "documented three-call path … without bespoke framework plumbing".
  - Sources: adversarial and edge-case lenses, plus retro docs check.
- **SR-3 Epic Story 12.1 AC5 (Fluent components, no custom theme) was left out of the spec's acceptance criteria. Accept; the evidence is recorded here.**
  - `spec-12-1-i-adopter-proof-kit.md:56-60` lists four acceptance criteria. The epic declares five (`epics.md:3230-3233`).
  - Retro inspection finds AC5 met:
    - The fixture renders `FrontComposerShell`, `FluentStack`, `FcPageHeader`, and generated components.
    - `App.razor` is only the host document.
    - There is no `.css`, theme override, legacy token, or raw control under `samples/AdopterProofKit/v1`.
- **SR-4 Story 12.2 counts as `done` without delivery. Accept (triaged earlier).**
  - `sprint-status.yaml:196` shows `done` with a comment, and ADOPT-APP-1 is `not-required`.
  - The validator admits no other lifecycle state (`eng/validate-story-artifacts.py:197`). This was already triaged at `spec-12-2-select-a-substitute-adopter.md:46`.
  - Epic 12 delivered one implementation story.
- **SR-5 The G-6 decision's "Tracking effect" still says Story 12.2 "remains conditional in the backlog". Accept.**
  - Source: `tests/tenants-g6-product-decision-2026-09-26.md:22`.
  - The record is dated and was intentionally left unedited (`spec-12-2-select-a-substitute-adopter.md:36`). The PRD D-7 row (`prd.md:681`) carries the closure.

### Diff-scope review (bmad-review: adversarial, edge-case-hunter, verification-gap)

The review covered the Epic-12-owned paths in `eed4f8e7^..1169c6a8` (1,771 diff lines), weighted toward the 12.1 ↔ 13.1 and 12.1 ↔ G-6 boundaries.

- **VG-1 CI has never executed Gate 4a or the adopter runner tests, and no check makes Quality blocking. Fix now.**
  - Sources: all three lenses, re-verified live with `gh`.
  - All 14 `quality.yml` runs from `89e2653b` (2026-09-24) to `812de2fe` (2026-09-26) concluded `failure`. That includes run `36101225408` on the G-6 candidate `05d12200`.
  - Each failed at "Gate 2b: Infrastructure governance and telemetry contracts" on one test: `CiGovernanceTests.EventStoreRuntimeIdentitySeparatesCurrentCompatibilityFromHistoricalApproval` (`CiGovernanceTests.cs:4537`, EventStore gitlink pin). It is the same test in runs `35988363388`, `36101225408`, `36221578732`, and `36278272009`.
  - Root cause: the test pins `git ls-tree HEAD references/Hexalith.EventStore` to the `currentSourceSha` recorded in the runtime-identity evidence, `bf03d57c…` (`CiGovernanceTests.cs:4532-4537`), which was set at `4fd9e0b1` (2026-09-23).
    - The gitlink has since moved 11 times without an evidence refresh: `git log a2581001^..HEAD -- references/Hexalith.EventStore`.
    - Four of those moves are Epic 12-era commits: `1b5b6353` (a gitlink-only bump), and `d7553fb2`, `05d12200`, and `39bc8258`, which bundled Story 12.2 spec edits with gitlink bumps.
    - The G-6 candidate `05d12200` is itself one of those bumps.
    - The worktree for this retro again carried an uncommitted EventStore gitlink change (`3942057d`).
  - "Gate 2b: Adopter proof runner tests" and "Gate 4a: Adopter proof kit smoke" were `skipped` in every run.
  - The last green Quality run was 2026-09-20 (`a2581001`), before Epic 12 began.
  - `gh api …/rules/branches/main` and `…/rulesets` both return `[]`, and every run since 2026-09-03 is `push`, not `pull_request`.
  - The 12.1 review resolution (`spec-12-1-i-adopter-proof-kit.md:67`) and commit `89e2653b` say "blocking Gate 4a … so Shell markup, diagnostic, or type drift fails CI". That has never been true in CI.
  - `932e5485` (nav flyout restructure) and the other Story 13.1/13.2 Shell changes reached `main` with no kit check. This retro's local run (Behavior verification) is the first proof against them.
  - Gate 4a also uploads no result or diagnostics on failure (`quality.yml:620-631`). Its runtime selection takes the last ASP.NET Core 10.x runtime without checking for a matching `Microsoft.NETCore.App` (`:624`) (adversarial lens; reported, not re-verified).
  - **Prevention:**
    - A gate added to close a review finding counts only once a green run of that gate is linked in the story.
    - A red `main` must be treated as masking every later step.
    - A gitlink bump to a pinned submodule must not ride along in a story commit without its evidence refresh.
- **VG-2 The runner's exact bootstrap diagnostics and the fixture identity are pinned only on the runner side. Defer.** Gate 4a covers these once it runs; see the action items.
  - The runner requires the full strings in `NEGATIVE_DIAGNOSTICS` (`eng/adopter_proof.py:41-44`).
  - Shell tests assert only fragments (`FrontComposerBootstrapGuardTests.cs:51-53`, `:85-87`).
  - The runner tests feed the runner's own constants back into it (`test_adopter_proof.py:233`, `:239`, `:259-260`).
  - The `ProofUserContextAccessor` identity is exercised only by Gate 4a.
  - Source: verification-gap lens, re-verified by grep.
- **VG-3 No test proves `main()` exits nonzero on a failed proof. Fix now (small).**
  - The only call is `test_adopter_proof.py:397`, and it asserts `0` on a passing run.
  - Gate 4a relies only on the exit code.
  - Source: verification-gap lens, re-verified.
- **AD-1 G-6 has no revalidation trigger. Open question for the Product Owner.**
  - G-6 is closed on candidate `05d12200` (`prd.md:33`).
  - Since then, `src/Hexalith.FrontComposer.Shell` has changed in 78 files (2,700 insertions, `git diff --stat 05d12200..HEAD`), including scope, navigation, and home rendering.
  - Nothing states when a later readiness candidate needs a fresh adopter proof. The only wording is the Story 12.2 Intent ("if a later readiness candidate needs fresh adopter proof").
  - Source: adversarial lens, re-verified.
- **AD-2 The role overlap behind "independent" evidence is not recorded. Open question for the Product Owner.**
  - The G-6 decision calls the Tenants evidence independent (`tenants-g6-product-decision-2026-09-26.md:7`).
  - The kit, the Tenants evidence commit `04f68c60` (2026-09-26T07:29), and the acceptance commit `4dcf1c6f` (07:41) share one git author.
  - The decision names a role, "Product Owner", but records no maintainer-versus-approver role overlap. The PRD asks for explicit role records elsewhere ("role equivalence is never inferred", `prd.md:32`).
  - Source: adversarial lens, re-verified.
- **AD-3 PRD G-6, SM-1, and OI-5 cite the Tenants evidence as unpinned submodule working-tree paths. Defer.**
  - Only the decision document pins Tenants `04f68c60`. A later gitlink bump could change the files at those paths.
  - Sources: adversarial and edge-case lenses.
- **AD-4 The fixture's `ProofUserContextAccessor` is public and registered unconditionally in a Production-environment host. Defer.**
  - Source: `Program.cs:64`, `ProofUserContextAccessor.cs`.
  - The risk is low because the kit is not a starter template (`epic-12-context.md:26`). Guarding it behind a proof-only switch or making it `internal` is cheap.
- **EC-1 Runner hardening. Defer as one bundle.** Re-verified:
  - A corrupt deflate stream in a nuspec raises `zlib.error`, which the `except` list at `eng/adopter_proof.py:94` misses. The run then ends in a traceback with no result JSON.
  - `_valid_endpoint` (`:156`) accepts `http://h:99999`, `http://h:abc`, and `http://exa mple.com`, which the host's `Uri.TryCreate` rejects. The failure is misreported as `host-start-or-render-failed`, although the run still fails closed.
  - The guide's hash-verification snippet uses `assert` (`adopter-bootstrap-proof.md:53-55`), so `python3 -O` strips the checks.

  Reported by the edge-case lens, not re-verified:
  - A non-10.x `--runtime-version` is not rejected up front.
  - Probes go through an `http_proxy`.
  - A relative `--dotnet` path resolves against the changed working directory.
  - Host output is decoded with the locale encoding.
- **Accepted earlier, not re-flagged:**
  - Nuspec-declared provenance is self-consistency only: 12.1 triage B1 (`spec-12-1-i-adopter-proof-kit.md:119`).
  - The ephemeral-port race and prerender-only probing were rejected in 12.1 review pass 2 (`:87-104`).

### Confirmed wins

- **W-1:** Review pass 2 ran a real packed proof instead of trusting mocks. It caught the cross-epic break caused by Story 13.1's scope gate before 12.1 closed (`spec-12-1-i-adopter-proof-kit.md:85`).
- **W-2:** The kit works at today's HEAD `1169c6a8`, including after the unproven Story 13.1 and 13.2 Shell changes, and it fails closed on a provenance mismatch. See Behavior verification.
- **W-3:** G-6 was accepted through an explicit, scoped Product review rather than inferred from `result: pass`. The review recomputed archive hashes and stated its limits (`tenants-g6-product-decision-2026-09-26.md:9-20`).
- **W-4:** The Story 12.2 closure was also handled cleanly:
  - no fabricated D-7 artifact
  - dated historical records left untouched
  - an unrelated EventStore gitlink kept out of the commit
  - the commit message validated with commitlint (`spec-12-2-select-a-substitute-adopter.md:36-40`)

## Behavior verification

Epic 12 changed runtime behavior: it added a runnable fixture and a runner. This retro exercised the kit end to end at HEAD `1169c6a8` (2026-09-27):

1. Packed the four candidate packages (`Contracts`, `Contracts.UI`, `Shell`, `SourceTools`) at `4.4.0-ci` with `dotnet pack -c Release` into the session scratchpad. All four exited 0.
2. Ran the exact Gate 4a command: `python3 eng/adopter_proof.py --candidate-sha <HEAD> --package-version 4.4.0-ci --runtime-version 10.0.12 --eventstore-endpoint http://127.0.0.1:1 …` with SDK 10.0.401.
   - **Result: `pass`.** `package_identity.verified: true`.
   - All four assertions were true: `projection_rendered`, `command_rendered`, `bootstrap_rejected`, and `empty_registry_rendered`.
   - The result holds no endpoint, identity, or path.
3. Negative control: re-ran with `--candidate-sha` set to `HEAD~1`. **Result: `fail` (`package-candidate-mismatch`)**, exit 1, with every assertion false.
4. `python3 -m unittest tests/eng/test_adopter_proof.py` ran 25 tests. All passed.

Not exercised:
- Interactive circuit behavior. The kit asserts prerendered HTML by design.
- A live EventStore command round trip. Neither the kit nor G-6 claims one.
- The Tenants-side run, whose modified fixture is not available (SR-1).

## Previous-retro follow-through

Source: the `action_items` in `../../archive-v6/sprint-status.yaml`, compared with `epic-11-retro-2026-09-10.md:77-88`.

- **E11R-AI-2 through E11R-AI-8** are already `done`. No transition is needed.
- **E11R-AI-1** (`id: E11R-AI-1`, epic 11): **no evidence found that it landed.**
  - `git log --since=2026-09-10 --grep` finds no EVT-ID-1, EVT-APP-1, or E11R-AI-1 work.
  - EVT-ID-1 is still `proposed` and EVT-APP-1 is still `open` in `approved_change_backlog`.
  - Its G-3 area is now the direct cause of red CI (VG-1).
  - **Proposed status: none. It stays `open`.**
- **E9-APP-1** (`id: E9-APP-1`, epic 9): no evidence found. No dated Product record for the Story 9.8 packet exists under `tests/`. **Proposed status: none.**
- **GOV-1** (legacy entry, no id, `epic: governance`): not re-checked beyond `git log`. The only related change since the Epic 11 retro is the specification commit `7a44fcb8` (2026-09-11). **Proposed status: none.**
- **REL-AI-1** (legacy entry, no id, `epic: release`): not re-checked. It is outside Epic 12's evidence. **Proposed status: none.**

## Action items

These are proposed for the normal dev loop. Items marked *reconciliation* are spec changes a human applies; this retro has not written them into any spec.

1. **E12R-AI-1: CI maintainer.** Make the adopter-proof gates actually run and block (VG-1, VG-3):
   - Move "Gate 2b: Adopter proof runner tests" and Gate 4a, together with the pack step Gate 4a needs, out from behind unrelated Gate 2b failures. Use either their own job or `if: ${{ !cancelled() }}`.
   - Upload the result JSON on failure.
   - Select a runtime patch that is present for both `Microsoft.NETCore.App` and `Microsoft.AspNetCore.App`.
   - Pin both steps as blocking in a `CiGovernanceTests` fact.
   - Add a test that `main()` returns 1 on a failed proof.
   - Record one green Gate 4a run URL in `tickets/story-i-adopt-kit-1-publish-a-deterministic-three-call-adopter-pro-plan.md`.
2. **E12R-AI-2: Architect and Release Owner.** Return `quality.yml` to green without weakening the G-3 pin (VG-1 root cause):
   - Either realign `references/Hexalith.EventStore` to the evidence-bound SHA, or advance the evidence through EVT-ID-1 (see E11R-AI-1).
   - Stop bundling pinned-submodule gitlink bumps into story or spec commits.
3. **E12R-AI-3: FrontComposer maintainer (Developer).** Ship adopter kit v2 before any G-6 re-proof or D-7 substitution (SR-1):
   - Parameterize the adopter's domain through a committed surface manifest: assembly and marker, surfaces, routes, fragments, and nav tag.
   - Bind the kit's identity (runner and fixture digests) in the result.
   - Document the substitution procedure and any host or build settings it needs.
   - Require the adopter's consumer layout to be committed alongside its evidence.
4. **E12R-AI-4: Technical Writer and Product Owner (reconciliation).** Reconcile the "three-call path" with the Story 13.1 identity requirement (SR-2):
   - Document the required tenant and user source in the Quickstart section of `docs/reference/components/front-composer-shell.md`. This closes `deferred-work.md:9847`.
   - Propose PRD G-6 and SM-1 wording of "three calls plus an identity source".
   - Rename the kit's `empty_registry_rendered` assertion, or document it as identity-backed.
5. **E12R-AI-5: Product Owner (reconciliation).** Append a dated addendum to the G-6 record (AD-1, AD-2, AD-3) that:
   - states when a later readiness candidate needs fresh adopter proof
   - records the role overlap behind the "independent" Tenants evidence
   - cites the Tenants evidence at commit `04f68c60` in PRD G-6, SM-1, and OI-5
6. **E12R-AI-6: Developer.** Harden the runner and fixture as one bundle (EC-1, VG-2, AD-4):
   - Catch `zlib.error` and `EOFError`.
   - Align `_valid_endpoint` with `Uri.TryCreate`.
   - Replace the `assert` statements in the guide's hash snippet.
   - Reject non-10.x runtimes up front.
   - Bypass the proxy for loopback probes, and resolve the `--dotnet` path.
   - Add a Shell fact pinning the two exact bootstrap diagnostic strings.
   - Put `ProofUserContextAccessor` behind a proof-only switch, or make it `internal`.
7. **E12R-AI-7: Scrum Master. Done during this retro.** `epic-12` was moved to `done` in `../../archive-v6/sprint-status.yaml` on 2026-09-27 at the user's direction, now that both stories are `done`. This resolves the ask in `deferred-work.md:9903`; the ledger entry itself is left for the sweep. Because it is already done, it was not appended to `action_items`.

## Acceptance verdict

**Verdict: accepted-with-open-items** (declared criteria). The machine verdict was confirmed by the user's decision on 2026-09-27.

Every Epic 12 story is `done`, and `pending_stories` is empty. Judged against the declared Story 12.1 criteria (`epics.md:3208-3233`):

- **AC1** (three-call consumer renders a generated projection and command, with no private paths or replacement UI): **met.** It was re-proven by this retro at HEAD `1169c6a8`. SR-2 records that an identity source is now required as well.
- **AC2** (a missing or misordered stage fails before render; an empty registry is valid): **met.** `bootstrap_rejected` and `empty_registry_rendered` are true, with identity injected (SR-2).
- **AC3** (external proof binds SHA, packages, runtime, assertions, date, and result, redacted): **met by the accepted Tenants result.** Its reproducibility is limited (SR-1), and the Product Owner explicitly accepted it.
- **AC4** (existing regressions cited, not duplicated): **met** (`adopter-bootstrap-proof.md:64`).
- **AC5** (Fluent components; no raw controls, custom theme, or legacy tokens): **met** on retro inspection (SR-3).

Story 12.2's criteria were not exercised. The story's trigger never fired, and the Product Owner closed it on 2026-09-27.

No finding makes a declared criterion false. The open items are:

- **VG-1:** the claimed CI guard has never run.
- **SR-1:** the external evidence cannot be reproduced from committed artifacts.
- **SR-2:** the Shell documentation lags the identity requirement.
- **AD-1** and **AD-2:** questions about the G-6 record.

These are tracked as E12R-AI-1 through E12R-AI-7.

**Human decision (2026-09-27):** the user accepted Epic 12 with open items. They chose to record E12R-AI-1 through E12R-AI-6 as open `action_items`, and to move `epic-12` to `done`.

## Open questions

- **Does G-6 need a fresh adopter proof per readiness candidate?** If so, what change since `05d12200` triggers one (AD-1)? The answer decides whether E12R-AI-3 is urgent or only needed before a D-7 substitution.
- **Should the PRD's "three-call path" be amended** to three calls plus an identity source, or should the Shell provide an identity seam inside the documented sequence (SR-2)?
- **How should one person holding the FrontComposer-maintainer, Tenants-maintainer, and Product Owner roles be recorded** for evidence the PRD calls independent (AD-2)?
- **Session logs were unavailable.** Why the 2026-09-24 Tenants run used the kit unmodified, and then the 2026-09-25 run forked it, is known only from the dated notes.
