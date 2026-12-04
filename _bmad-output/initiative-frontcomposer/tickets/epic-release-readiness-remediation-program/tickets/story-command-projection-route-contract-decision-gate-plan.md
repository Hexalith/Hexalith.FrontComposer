---
created: "2026-07-05"
completed: "2026-07-05"
owner: "Architect + Product"
contract: "_bmad-output/contracts/fc-route-generated-command-route-contract-2026-07-05.md"
type: "chore"
status: "done"
title: "Command/projection route-contract decision gate"
ticket: 0
story_id: "11.0"
story_key: "11-0-command-projection-route-contract-decision-gate"
v6_source: "_bmad-output/implementation-artifacts/11-0-command-projection-route-contract-decision-gate.md"
---

# Story 11.0: Command/projection route-contract decision gate

Status: done

## Story

As a Product Owner and Architect,
I want the command route family selected before Epic 11 implementation starts,
so that command activation from the palette and empty-state CTA targets real generated pages.

## Decision

The canonical generated command route family is:

```text
/commands/{BoundedContext}/{CommandTypeName}
```

Projection routes remain unchanged. The historical `/domain/{bounded-context-kebab}/{command-type-kebab}`
command activation family is not canonical and must not be emitted by new framework-owned command
activation paths.

The decision is recorded in `_bmad-output/contracts/fc-route-generated-command-route-contract-2026-07-05.md`.

## Acceptance Criteria

1. Given the current route families - projection links `/{bc-lower}/{proj-kebab}`, palette/CTA
   command links `/domain/{kebab}/{kebab}`, and generated command pages
   `/commands/{BC}/{TypeName}` - when Architect + Product review the route contract, then they
   select one canonical command route family and record the decision in a contract artifact.

   Result: done. The selected family is `/commands/{BoundedContext}/{CommandTypeName}`.

2. Given the route decision is recorded, when Story 11.7 is created, then it implements only the
   selected route contract and adds the e2e route-activation pin.

   Result: done at decision level. Story 11.7 remains the implementation story.

3. Given Story 11.0 is not done, when any Story 11.1+ `create-story` request is made, then the
   request is blocked with the dated owner and decision status.

   Result: done. Story 11.0 no longer blocks Story 11.1+ `create-story` work. Story 11.7 remains
   blocked from ready-for-dev only until it cites and implements the recorded contract.

## Implementation Handoff

Story 11.7 must update palette command entries, projection empty-state CTAs, and any other
framework-owned command activation surfaces to target `/commands/{BoundedContext}/{CommandTypeName}`.
It must also add an e2e pin proving command activation lands on a generated command page that exists.

Compatibility for old `/domain/...` recent routes is optional and transitional. If Story 11.7 adds it,
the compatibility route must redirect or alias to `/commands/...` and must not become the advertised
route family.

## Dev Agent Record

### Agent Model Used

GPT-5 Codex

### Completion Notes

- Recorded the FC-ROUTE generated command route contract.
- Updated planning and sprint-status artifacts so the Story 11.0 decision gate is no longer open.
- No source code was changed; implementation remains owned by Story 11.7.

### File List

- `_bmad-output/contracts/fc-route-generated-command-route-contract-2026-07-05.md`
- `_bmad-output/initiative-frontcomposer/tickets/epic-release-readiness-remediation-program/tickets/story-command-projection-route-contract-decision-gate-plan.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/epics.md`
- `_bmad-output/initiative-frontcomposer/prd-frontcomposer/prd-frontcomposer.md`
- `_bmad-output/planning-artifacts/prds/prd-frontcomposer-2026-07-05/prd.md`
- `_bmad-output/initiative-frontcomposer/sprint-change-proposal-2026-07-05-e11-route-contract-decision/sprint-change-proposal-2026-07-05-e11-route-contract-decision.md`
- `_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml`

### Test Evidence

Not run. This story records a planning/contract decision only and does not change source code.
Story 11.7 must provide focused unit/e2e verification when it implements the route change.


## Migration provenance

[Original source at the migration checkpoint](https://github.com/Hexalith/Hexalith.FrontComposer/blob/26e62843352389622b9633a6a79d7fbfcb9ccbfd/_bmad-output/implementation-artifacts/11-0-command-projection-route-contract-decision-gate.md).

**Traces:** R2, R9. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

Decision status: **done 2026-07-05**. Canonical generated command route family is
`/commands/{BoundedContext}/{CommandTypeName}`. Contract:
`_bmad-output/contracts/fc-route-generated-command-route-contract-2026-07-05.md`.

As a Product Owner and Architect,
I want the command route family selected before Epic 11 implementation starts,
So that command activation from the palette and empty-state CTA targets real generated pages.

**Acceptance Criteria:**

**Given** the current route families — projection links `/{bc-lower}/{proj-kebab}`, palette/CTA command links (`/domain/{kebab}/{kebab}`), and generated command pages (`/commands/{BC}/{TypeName}`),
**When** Architect + Product review the route contract,
**Then** they select one canonical command route family and record the decision in a contract artifact or `../../../architecture-frontcomposer/architecture-frontcomposer.md` section. *(H10 remainder; refines FR-10 / UX-DR4.)*

**Given** the route decision is recorded,
**When** Story 11.7 is created,
**Then** it implements only the selected route contract and adds the e2e route-activation pin.

**Given** Story 11.0 is not done,
**When** any Story 11.1+ `create-story` request is made,
**Then** the request is blocked with the dated owner and decision status.
