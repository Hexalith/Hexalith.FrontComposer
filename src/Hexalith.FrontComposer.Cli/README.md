# Hexalith FrontComposer CLI

`frontcomposer` is the command-line inspection and migration tool for Hexalith FrontComposer.

Use `frontcomposer inspect` to view generated source output under the deterministic
`obj/{Configuration}/{TargetFramework}/generated/HexalithFrontComposer` contract, and
`frontcomposer migrate --from <version> --to <version>` to preview or apply allowlisted
FrontComposer migration fixes.

Dry-run is the default migration mode. Source-writing migrations require `--apply`.

## Inspect Output Notes

`inspect --format json` emits `schemaVersion: frontcomposer.cli.inspect.v1` with a `summary`
containing `generatedFiles`, `forms`, `grids`, `registrations`, `mcpManifestEntries`, `warnings`,
and `errors`.

Generated files are reported in deterministic order by related type, generated-file family, then
project-relative path. The v1 `mcpManifestEntries` field counts generated files classified as
`FrontComposerMcpManifest.g.cs`; it does not parse command or resource descriptors inside the
manifest source file. `__FrontComposerProjectionTemplatesRegistration.g.cs` is reported separately
as `TemplateManifest`.

`inspect` reads top-level `*.diagnostics.json` sidecars from the generated-output directory. Only
diagnostics whose IDs start with `HFC` are reported. Missing optional fields emit empty strings
except that global diagnostics have a null `relatedType` and remain visible under `--type`.
Malformed or unreadable sidecars produce one `HFCM0002` warning each, and unsafe sidecar paths
are redacted. `--severity` and `--type` filtering are applied
before `--fail-on-warning` or `--fail-on-error` determines the final exit code. Severity filtering
uses threshold semantics: `hidden` includes all diagnostics, `info` includes Info/Warning/Error,
`warning` includes Warning/Error, and `error` includes Error only.

## Exit Codes and Fail Flags

| Code | Meaning |
| --- | --- |
| `0` | Command completed successfully. |
| `1` | `--fail-on-findings`, `--fail-on-warning`, or `--fail-on-error` intentionally promoted findings to a non-zero result. |
| `2` | Invalid, unsupported, or ambiguous input such as multiple discovered projects, `.slnx`, `.fsproj`, malformed `.sln` project entries, or an unsupported migration edge. |
| `3` | `inspect` could not find generated output and suggests building the selected project. |
| `4` | A filesystem, cancellation, workspace setup, or apply/write failure prevented a clean result. |

`inspect --fail-on-error` returns code `1` when any emitted diagnostic is an error.
`inspect --fail-on-warning` is stricter and returns code `1` when any warning or error is
emitted. When both flags are supplied, the warning-or-error rule wins. JSON output includes
the same warning/error counts under `summary`; consumers should use the exit code as the
applied fail behavior.

## Migration Output Notes

`migrate --format json` reports source paths as selected-project-relative paths whenever the CLI can
identify a project document. Apply-time failures use the planned source file's project-relative path.
Early planning failures that occur before any source document is identified, such as workspace
initialization failures, report the selected project file name instead.

`migrate --format json` emits:

- `schemaVersion`: `frontcomposer.cli.migrate.v1`.
- `applied`: `true` only when `--apply` ran to completion and every planned write succeeded.
- `summary`: `changed`, `unchanged`, `skipped`, `failed`, `manualOnly`, and `conflicts` counts.
- `entries[]`: `diagnosticId`, `kind`, project-relative `path`, `what`, `expected`, `got`, `fix`,
  `docsLink`, informational `diff`, and `formattingApplied`.

Unified diffs are bounded informational output, not a patch-applicability contract. Single-line
fields escape C0 controls and DEL within a content budget. Diff bodies retain carriage returns,
line feeds, tabs, and C1 controls. Diff header paths escape backslashes, control characters,
Unicode line separators, and bidirectional controls. Output is not semantically scrubbed of
usernames, tenant values, or secrets, so review captured output before sharing it.

The migration planner reads explicit `<Compile Include="...">` project items and the SDK-style
default `**/*.cs` shape used by FrontComposer fixtures. More complex MSBuild glob semantics and item
transforms are intentionally conservative for the current migration contract. Project files that contain top-level
`<Import>` elements produce a warning because imported `Compile` items are not evaluated by the CLI;
files that are not resolved as explicit project documents are not migrated.

Project selection precedence is deterministic: explicit `--project` wins, explicit `--solution`
may select exactly one `.csproj`, and a current directory with exactly one `.csproj` is allowed.
Ambiguous discovery, `.slnx`, `.fsproj`, malformed `.sln` project entries, and unsupported
solution project types fail closed with sanitized guidance.

Migration reads UTF-8, UTF-8 with BOM, UTF-16 LE/BE, and UTF-32 LE/BE source files. For files
starting with `FF FE 00 00`, an exact 4-byte buffer resolves to an empty UTF-32 LE BOM by standard
BOM precedence, while longer buffers select UTF-32 LE only when the remaining payload is a multiple
of 4 bytes of valid Unicode scalar values and otherwise fall back to UTF-16 LE. Unknown byte
encodings fail closed rather than replacing invalid bytes, and files larger than 16 MiB are refused
before decoding. The `formattingApplied` field is reserved for future formatter-backed edges and is
currently always `false`.

Apply mode writes each changed source file through a same-directory temporary file before replacing
the original target. If the process is interrupted before replacement, the original source remains in
place and the temporary file is cleaned up on a best-effort basis.

## Manual-Only Migration Diagnostics (HFCM9002)

Manual-only migration diagnostics (HFCM9002) are detected by reading
`*.diagnostics.json` sidecar files under
`obj/{Configuration}/{TargetFramework}/generated/HexalithFrontComposer/`. The current sidecar
reader is wired to synthetic test fixtures only; adopter builds do not yet produce production
SourceTools HFCM9002 sidecars. Until a production emitter is implemented and pinned, HFCM9002 is a
manual-only migration contract for hand-crafted sidecar evidence, not a promise that normal builds
will generate migration sidecars.

Each unreadable sidecar or sidecar with malformed JSON or diagnostic entries produces one
manual-only sentinel. Valid entries in the same sidecar are still reported. A failure to enumerate
the sidecar directory produces a manual-only sentinel for `obj`. If a valid diagnostic refers to
a source the migration could not scan, its manual finding asks you to regenerate the diagnostics.

Sidecar `path` values are matched using normalized project-relative source paths. Drive-relative
paths (`C:foo.cs`), URI-shaped paths, control characters, traversal, and paths outside the selected
project produce a manual-only sentinel under `__sidecar__/`.

On SDKs that provide `dnx`, `dnx frontcomposer ...` can be used as a convenience after the package
is available from a feed. Local tool manifests and `dotnet tool install` remain the primary
installation paths.
