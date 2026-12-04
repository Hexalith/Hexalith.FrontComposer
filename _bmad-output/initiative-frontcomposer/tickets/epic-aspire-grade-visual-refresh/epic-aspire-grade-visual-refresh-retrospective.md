---
title: "Epic 8 Retrospective - Aspire-grade Visual Refresh"
epic: 8
epic_title: "Aspire-grade Visual Refresh"
date: "2026-06-25"
facilitator: "Amelia (Developer)"
mode: "YOLO / autonomous"
status: "complete"
next_epic: null
next_epic_title: null
---

# Team Retrospective - Epic 8: Aspire-grade Visual Refresh

> **Run mode.** This retrospective was executed autonomously. No live user input was supplied; every
> observation and decision below was synthesized from `../../archive-v6/sprint-status.yaml`, Epic 8 story files,
> story review notes, the Epic 7 retrospective, the Epic 8 correct-course proposal, architecture
> docs, public component docs, and implementation code.

## 1. Epic Review

Amelia (Developer): "Administrator, sprint-status shows all seven Epic 8 stories are done, so I am
auto-confirming Epic 8 for this retrospective."

Winston (Architect): "The epic translated Aspire Dashboard polish into FrontComposer's Fluent v5
and Fluent 2-token constraints without copying banned v4/FAST patterns."

Murat (Test Architect): "The quality signal is strong: every story reached done after focused
Release builds, direct xUnit lanes, governance checks, and adversarial review. The repeated lesson is
that visual work needs rendered-DOM proof, not just source-string assertions."

### Delivery Summary

| Metric | Result |
|---|---|
| Stories completed | 7 / 7 |
| Retrospective status before this run | `optional` |
| Primary delivery | Neutral shell chrome, accent-as-thread guard, header logo slot, compact density and sticky grids, unified navigation rail with flyout, reusable `FcPageToolbar`, and generated status icons |
| Production incidents | None recorded |
| Source changes with behavior impact | Shell layout/navigation/status components, SourceTools projection grid/status emitters, FC-DOC pages, governance tests, and generated Verify snapshots |
| Verification evidence | Story records show clean focused Release builds and direct xUnit lanes; broad Shell non-Contract lanes were green after review fixes |
| Test-lane caveat | Solution VSTest and Playwright browser execution remain socket-blocked locally; e2e typecheck passed where recorded, and browser/visual baselines remain CI-gated |

### What Went Well

1. **The visual direction stayed inside architecture constraints.** Story 8.1 removed the teal
   header fill, Story 8.2 locked the accent-as-thread rule, and later stories preserved the guard.

2. **The epic converted design intent into reusable framework assets.** The new rail and
   `FcPageToolbar` are framework-owned patterns rather than host-specific page tweaks.

3. **Source generator changes were scoped and pinned.** Story 8.4 added sticky generated
   `FluentDataGrid` headers, and Story 8.7 moved `[ProjectionBadge]` status members to `FcStatusIcon`
   through the emitter instead of editing generated output.

4. **Review found real defects before closure.** The reviews caught dead `::part()` selectors,
   dead scoped CSS on Fluent components, a no-op filled icon variant, stale UI-coupled nav handlers,
   an invalid Playwright touch assumption, and one missing custom-logo accessibility assertion.

5. **Count/status separation became clearer.** Generated status enum cells now use icons with
   accessible labels; numeric count, navigation, filter-chip, and optimistic summary surfaces remain
   `FluentBadge` pills.

### Challenges And Growth Areas

1. **Fluent component DOM assumptions repeated.** Stories 8.4 and 8.6 both shipped initial CSS that
   did not attach to rendered DOM. Future visual stories need rendered-DOM or computed-style proof
   when styling Fluent web components.

2. **Some tests initially proved source intent rather than user-visible behavior.** Review had to
   harden tests so they detected no-op selectors, no-op icon variants, and inaccessible logo markup.

3. **Story task wording drifted from implementation reality.** Story 8.5 had stale task text about
   `FrontComposerNavigationCapabilityBadgeTests`; the actual coverage lived elsewhere.

4. **Reference docs lagged behind the implementation.** After Story 8.3 and Story 8.5, public docs
   still described a locked 7-parameter shell surface and the deleted `FcCollapsedNavRail`.

5. **Browser evidence remains partially deferred to CI.** Story records consistently named socket
   blockers, but visual baselines and Playwright browser lanes still need environment-backed closure.

## 2. Previous-Retro Follow-Through

| Epic 7 action | Epic 8 evidence | Status |
|---|---|---|
| E7-AI-1: add mechanical changed-file vs File List reconciliation before promotion | Epic 8 reviews still corrected stale task/file evidence and story-record claims; no mechanical check was introduced | In progress |
| E7-AI-2: remove stale historical ownership from adopter-facing docs where behavior changed | Epic 8 updated status docs during Story 8.7, but shell/navigation public docs still had current-state drift found in this retro | In progress |
| E7-AI-3: treat text output parity as CLI contract coverage | Not applicable to this UI epic; no CLI text-output surface changed | Not applicable |
| E7-AI-4: keep HFCM9002 production emission as explicit future design work | Not touched; no regression found | Completed |
| E7-AI-5: keep Testing redaction tests in the default lane | Not touched; no regression found | Completed |

## 3. Key Learnings

- **For Fluent components, attach proof matters.** CSS isolation and `::part()` assumptions are not
  enough when the rendered DOM is owned by Fluent components.
- **Icon variants must be visually distinct, not just semantically named.** Story 8.5 proved that
  a filled variant sharing the regular path is a product defect even when state and aria attributes
  are correct.
- **Accessibility branches need first-class bUnit pins.** The custom-logo `aria-hidden` branch and
  status icon accessible names should not rely only on browser lanes.
- **Reference docs need a post-epic sweep whenever public component surfaces change.** The appended
  shell parameters and deleted rail component were easy to miss because older contract language was
  still plausible.
- **Preserved state schema can outlive a UI producer.** `SidebarExpandedAction` and collapsed-group
  state remain intentionally retained even after deleting `FcCollapsedNavRail`; docs must describe
  current UI behavior without erasing compatibility context.

## 4. Next Epic Preparation

No Epic 9 is currently defined in `_bmad-output/initiative-frontcomposer/archive-v6/epics.md`. The next planning
activity should start from these carry-forward constraints:

| Constraint | Source | Decision |
|---|---|---|
| Host-A Tenants.UI page-body adoption remains outside framework scope | Epic 8 proposal and story notes | Keep as a separate Tenants correct-course under submodule approval |
| Visual browser lanes remain environment-gated locally | Stories 8.1, 8.6, 8.7 | Keep exact blocker records and use CI for visual/browser closure |
| Fluent component styling needs rendered-DOM proof | Stories 8.4 and 8.6 review fixes | Add attach/computed-style assertions for future visual stories |
| Public docs must track append-only shell surface changes | Story 8.3 and this documentation audit | Update current reference docs after public parameter changes |

## 5. Action Items

| ID | Category | Action | Owner | Success criteria |
|---|---|---|---|---|
| E8-AI-1 | Testing | Add a reusable visual-component checklist that requires rendered-DOM or computed-style proof for Fluent component layout/CSS changes | Test Architect | Future visual stories include an explicit rendered-DOM evidence item before review promotion |
| E8-AI-2 | Documentation | Keep shell/navigation reference docs synchronized with Story 8.3 and Story 8.5 public-surface changes | Technical Writer | `FrontComposerShell` and `Navigation` docs describe the appended logo parameters and unified rail without referencing deleted components |
| E8-AI-3 | Process | Make changed-file and story-task reconciliation mechanical before story review completion | QA automation maintainer | Review no longer discovers omitted files, stale task names, or deleted-component references in story-owned evidence |
| E8-AI-4 | Architecture | Preserve the accent-as-thread guard as a mandatory Shell governance lane for future chrome work | Architect | Any future Shell chrome story reports the accent-background guard result and keeps its allowlist empty |
| E8-AI-5 | Quality | Track browser/visual evidence gaps as named CI responsibilities rather than local unknowns | QA Engineer | Visual baselines and Playwright browser checks have explicit CI evidence or named follow-up rows |

## 6. Significant Discovery Check

No defined Epic 9 plan exists, so no downstream epic requires replanning. Epic 8 did surface two
planning-relevant discoveries:

1. Fluent UI v5 component styling must be verified against the actual rendered DOM. Static source
   assertions can pass while the UI remains unchanged.
2. Navigation compatibility state can remain even after the UI producer is removed. Public docs
   should explain the current unified rail while preserving schema compatibility in code comments
   and tests.

## 7. Readiness Assessment

| Dimension | Status |
|---|---|
| Story completion | Ready: 7/7 Epic 8 stories done |
| Testing and quality | Ready with caveat: focused builds and direct lanes are green; solution VSTest and Playwright browser lanes are locally socket-blocked |
| Deployment/release | Framework/package changes only; no service deployment applies |
| Stakeholder acceptance | Ready by story review evidence: every story ended with no critical/high blockers after review fixes |
| Technical health | Ready, with docs drift and visual evidence follow-through carried as action items |

## 8. Documentation Verification And Updates

The following documentation was reviewed after the retrospective against story evidence and current
implementation code. Updates were applied only where a discrepancy was verified.

| Document | Verification | Decision |
|---|---|---|
| `_bmad-output/project-docs/architecture.md` | §4.3 still listed `FcCollapsedNavRail` as a current converted component, but the component was deleted by Story 8.5. | Updated |
| `_bmad-output/project-docs/component-inventory.md` | Layout inventory still listed `FcCollapsedNavRail` and described `FcHamburgerToggle` as mobile/tablet-only; code shows `FrontComposerNavigation` owns both 72px and 48px rail modes and the hamburger is always visible. | Updated |
| `_bmad-output/initiative-frontcomposer/archive-v6/epics.md` | The current UX-DR3 summary still named `FcCollapsedNavRail`; Story 8.5 replaced it with a unified `FrontComposerNavigation` rail. Historical completed-story records were left unchanged as provenance. | Updated |
| `docs/reference/components/navigation.md` | Public navigation reference still described a `FluentNav` tree swapping to `FcCollapsedNavRail`; code shows unified `FluentButton` tiles plus `FluentMenu` flyouts inside `FrontComposerNavigation`. | Updated |
| `docs/reference/components/front-composer-shell.md` | Public shell reference still claimed a locked 7-parameter surface; code and Story 8.3 append `ContentLabel`, `ContentLabelledBy`, `HeaderLogo`, and `ShowDefaultHeaderLogo` beyond the older surface. | Updated |
| `docs/reference/components/datagrid.md` | Status-icon text already matches Story 8.7; no stale `FcStatusBadge` status-cell claim found. | No update |
| `docs/reference/components/page-toolbar.md` | Toolbar docs already match the Story 8.6 implementation using available Fluent v5 primitives rather than unavailable `FluentToolbar`/`FluentSearch`. | No update |
| `README.md` | Root README is high-level and contains no Epic 8 implementation guidance. | No update |
| `_bmad-output/project-docs/api-contracts.md` | No Epic 8 API contract drift found in the searched public-surface terms; status/navigation changes are component docs, not API-contract docs. | No update |

## 9. Closure

Amelia (Developer): "Epic 8 is reviewed and ready to close. The shell now matches the intended
Aspire-grade direction while staying inside FrontComposer's Fluent v5 rules."

Paige (Technical Writer): "The documentation sweep corrected current-reference drift and left
historical story artifacts alone as provenance."

Murat (Test Architect): "The next quality move is to make rendered-DOM proof routine for visual
stories and to keep browser evidence explicit when the local sandbox cannot run it."
