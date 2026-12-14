---
title: 'DW-1580 Validate required communication wire scalars'
type: bugfix
created: '2026-12-14'
status: built
baseline_revision: 'e4032a45fefe381cd90bd9dc38ac2c5443d1b27a'
route: full
route_source: pinned
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - AGENTS.md
  - CONTRIBUTING.md
  - _bmad-output/project-docs/architecture.md
  - references/Hexalith.AI.Tools/hexalith-llm-instructions.md
---

<frozen-after-approval reason="human-owned intent">

## Intent

**Problem.** Standalone JSON deserialization of communication DTOs can silently create null values for documented required strings. The supported EventStore transport uses separate SignalR positional mapping and ProblemDetails parsing.

**Approach.** Enforce the documented required JSON fields for CommandResult and ProjectionChangedDetail while keeping valid wire names and shapes. Demonstrate the actual transport behavior with focused tests.

## Boundaries & Constraints

**Always.** Preserve record constructor and deconstruction signatures, current serialization names and valid payloads, optional values and collection default semantics, the existing retryAfter format, and the SignalR positional message. A required string that is missing or null shall fail JSON deserialization. Keep existing production transport limits and redaction.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Contracts/Communication/CommandResult.cs` and `ProjectionChangedDetail.cs` own JSON attributes and positional properties. `ProblemDetailsPayload.cs` already coalesces its collection values.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/SignalRProjectionHubConnectionFactory.cs` implements positional mapping. `EventStoreResponseClassifier.cs` handles ProblemDetails and must continue using its existing bounded parser.
- `tests/Hexalith.FrontComposer.Contracts.Tests/Communication/Story114WireFormatTests.cs` pins JSON. `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore` has the adjacent real adapter tests.

## Tasks & Acceptance

- [x] `src/Hexalith.FrontComposer.Contracts/Communication/` Enforce JSON required and nonnull scalars without expanding the wire format or requiring an adopter-wide serializer option.
- [x] `tests/Hexalith.FrontComposer.Contracts.Tests/Communication/Story114WireFormatTests.cs` Exercise missing, null, and valid input without changing golden payload names.
- [x] `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/` Exercise the actual SignalR mapping and ProblemDetails parsing paths or point to existing behavior coverage and rerun it.

## Implementation Notes

Use a private source checkout and build output under `run-with-temp`. Copy only this item's changed files into the verification checkout. The parent owns the shared ledger, Git index, commit, and final identifier reseal if required.

`JsonRequired` enforces member presence. The explicit `IJsonOnDeserialized` callbacks enforce nonnull values during JSON object deserialization. The SignalR test feeds a handshake and a four-argument invocation to the production client over an in-memory connection. The existing `EventStoreResponseClassifierTests` cover bounded ProblemDetails parsing.

The Contracts Release build passed both target frameworks. All 16 wire-format tests and 59 Shell SignalR and ProblemDetails adapter tests passed.

## Plan Change Log

## Review Triage Log

| Verdict | Route | Evidence |
| --- | --- | --- |
| False | Preserve behavior | For duplicate tokens, the existing serializer supplies one effective value. The DTO rejects an effective null regardless of property presence and preserves the serializer policy. |
| Medium | Patch | The renamed and added test declarations require the scoped identifier reseal. |
| Low | Patch | The new asynchronous SignalR test must end its name with Async. |

## Verification

Build and run focused Release Contracts and EventStore adapter tests with `DiffEngine_Disabled=true`. Build both target frameworks of Contracts.

The focused checks used private `run-with-temp` checkouts of `41ad1336b` with this item's source and test edits applied.

- `dotnet build src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj -c Release -m:1 --disable-build-servers` built `net11.0` and `netstandard2.0` with zero warnings and errors.
- `dotnet build tests/Hexalith.FrontComposer.Contracts.Tests/Hexalith.FrontComposer.Contracts.Tests.csproj -c Release -m:1 --disable-build-servers` built with zero warnings and errors.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Contracts.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Contracts.Tests.dll -class '*Story114WireFormatTests'` passed 16 tests with zero failures and skips.
- `dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1 --disable-build-servers` built with zero warnings and errors.
- `DiffEngine_Disabled=true dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class '*SignalRProjectionHubConnectionFactoryTests' -class '*EventStoreResponseClassifierTests'` passed 59 tests with zero failures and skips.
- `git diff --check` passed for this item's source and test changes.
