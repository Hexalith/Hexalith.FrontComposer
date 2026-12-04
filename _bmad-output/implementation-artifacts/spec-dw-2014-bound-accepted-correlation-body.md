---
title: 'DW-2014 Bound optional accepted command correlation bodies'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A `202 Accepted` response proves command admission, but optional correlation recovery can buffer an unbounded response body while looking for an ID.

**Approach:** Apply a fixed byte budget to the optional accepted response body on both dispatch and recovery. Reject a declared oversize body before reading and enforce the budget while buffering even when no content length is available. Keep the header-first correlation path, the existing retry and deadline, and the original accepted command identity. Do not repurpose the configurable query response limit.

</frozen-after-approval>

## Implementation Notes

- Set the optional accepted-correlation body budget to the existing 1 MiB default, independent of the configured `MaxResponseBytes` used by queries. Query and command-status readers are unchanged.
- Call `LoadIntoBufferAsync` with the explicit budget before opening the original UTF-8 JSON stream reader. A known oversize body is declined up front. The final stream-length check also declines a larger buffer that a custom handler already created. This bounds the application's optional buffering and parsing, not transport read-ahead or response disposal/drain bytes.
- An oversize optional body now follows the existing recovery failure path. Acceptance is still observed at the headers, a returned header correlation skips the body, and a configured retry uses the original message ID and deadline.
- The streaming fixture checks below, at, and above the cap. A serializer-only fixture confirms writes cannot succeed past the buffer cap. Additional cases check declared oversize without access, pre-buffered input, the header-first path, UTF-8 BOM handling, and same-identity recovery. Timeout and cancellation fixtures exercise their valid serializer override without changing test assertions.
- `run-with-temp dotnet build tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj -c Release -m:1` passed with zero warnings and errors.
- `run-with-temp dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.EventStoreClientTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.EventStorePendingCommandStatusQueryTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.EventStoreQueryCacheIntegrationTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.EventStoreCommandClassifierIntegrationTests -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.EventStoreCancellationTests` passed all 143 tests without skips.

## Review Triage Log

- Patched: Cap HttpContent buffering before acquiring a parser stream, including serializer-only content and prebuffered responses.
- Clarified: The cap is application buffering and parsing, not transport drain bytes.
- Patched: Added oversized retry coverage while retaining the existing deadline, cancellation, and cleanup tests.
- Patched: Query and pending status behavior remain unchanged by restoring the shared query reader.
