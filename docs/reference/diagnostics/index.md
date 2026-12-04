---
title: "Diagnostics reference"
description: "Canonical HFC diagnostic reference generated from the diagnostic registry and docs stubs."
genre: reference
audience: adopter
ownerStory: 9-5-diataxis-documentation-site
status: published
reviewed: 2026-05-10
uid: frontcomposer.reference.diagnostics.index
slug: reference/diagnostics/
---

# Diagnostics reference

The canonical diagnostic registry is `docs/diagnostics/diagnostic-registry.json`. The published diagnostics reference turns those registry entries into DocFX content and validates that active, reserved, deprecated, and retired HFC entries have matching reference pages.

Diagnostic pages include problem, common causes, fix guidance, examples, suppression guidance, migration/deprecation notes, related diagnostics, and owner package metadata.

## EventStore command response warning

FrontComposer emits event 5602 for an accepted response when its optional body
contains invalid JSON, an unexpected JSON shape, or a malformed `correlationId`.
The warning applies to that response. The command remains accepted, and a
configured recovery retry may still recover the correlation ID. The warning's
structured `ContentType` is one of
`application/json`, `application/problem+json`, `text/plain` or `text/html`.
It is `absent` when no media type is available and `other` for every
unrecognized media type. Parameters and unrecognized subtypes are not logged.
