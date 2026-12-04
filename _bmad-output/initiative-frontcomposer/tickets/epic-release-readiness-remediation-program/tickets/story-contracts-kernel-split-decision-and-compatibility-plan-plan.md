---
type: "chore"
status: "done"
title: "Contracts kernel split decision and compatibility plan"
ticket: 8
story_id: "11.8"
story_key: "11-8-contracts-kernel-split-decision-and-compatibility-plan"
---

# Contracts kernel split decision and compatibility plan


## Migration provenance

No numbered v6 build record was present for this tracked item..

**Traces:** R8, R9, R10, R16. These v7 IDs reference the epic requirements traced from the v6 source.

## Original v6 story requirements

Decision status: **done 2026-07-05**. Approved package-boundary target: keep `Contracts` as the
netstandard2.0-clean wire/attribute/schema/diagnostic kernel, move the net10/Blazor/Fluent rendering
surface to `Contracts.UI`, and complete package compatibility/public API/deprecation evidence in the
pre-v1.0 window before Stories 11.11-11.14 are marked done. Contract:
`_bmad-output/contracts/fc-contracts-kernel-split-compatibility-plan-2026-07-05.md`.

As an Architect and Product Manager,
I want the Contracts kernel split and compatibility path explicitly approved,
So that package-impacting implementation stories do not start without a v1.0 migration plan.

**Acceptance Criteria:**

**Given** the net10/Blazor surface (`Typography`/`FcTypoToken`, `RenderFragment` contexts, `KeyboardEventArgs` members),
**When** Architect + PM review the kernel split,
**Then** they approve, defer, or narrow the split and record the compatibility plan before Story 11.11 starts. *(H11)*

**Given** the decision is recorded,
**When** implementation stories are created,
**Then** they are split into Contracts.UI assembly work, misplaced-type relocation, `QueryRequest` migration, and documentation/package-compat updates.

**Given** the decision amends the documented multi-TFM decision,
**When** the plan is approved,
**Then** the decision names the affected packages, expected public API baseline changes, deprecation path, and release compatibility posture.
*(Amends NFR-2 and FR-25; gates H11, M24, M25 implementation.)*
