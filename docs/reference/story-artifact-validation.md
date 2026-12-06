---
title: "Story artifact validation"
description: "Reference for story IDs, commit-scope dispositions, path labels, and strict reconciliation."
genre: reference
audience: framework-contributor
ownerStory: 9-7-add-story-id-and-commit-scope-evidence
status: published
reviewed: 2026-11-23
uid: frontcomposer.reference.story-artifact-validation
slug: reference/story-artifact-validation/
---

# Story artifact validation

Numbered story artifacts declare a canonical `story_id` and an immutable
`baseline_commit`. A v7 ticket plan can declare that revision as
`baseline_revision`; if both fields are present, they must refer to the same
revision. Before review or completion, validate the complete range and the current
workspace:

```bash
python3 eng/validate-story-artifacts.py --story <story-file> --candidate HEAD
```

## Invocation

Strict mode is the `--candidate` form above. It uses Git 2.30 or later for
option-safe revision lookup. It requires a story artifact and a resolvable baseline, and it checks every commit in `baseline..candidate` plus the
current workspace. It collects the commit paths in one batched Git diff while
keeping merge-resolution paths and pathless commits separate. Strict mode
includes Git submodule changes even if the repository ignores them. After collecting
the evidence, the validator resolves both refs again.
If a ref resolves to a different commit, validation fails and reports both commits.
A ref that can no longer be resolved also fails validation.

Legacy, best-effort mode omits `--candidate`. Use it for a freeform spec, a missing,
`NO_VCS`, or unresolvable `baseline_commit`, or an environment without git. It compares
the working tree against the baseline when one resolves and otherwise falls back to a
bare workspace diff, saying so on stdout. It reports no commit evidence.

| Option | Effect |
| --- | --- |
| `--candidate <ref>` | Strict mode. Requires `--story`; rejects an empty ref and `--changed-file`. |
| `--json` | With `--candidate`, write one JSON review result to stdout. |
| `--base <commit>` | Override the story's `baseline_commit`. An empty or unresolvable value fails; a story-declared baseline that cannot resolve degrades to the reported bare-diff fallback instead. |
| `--changed-file <path>` | Supply changed paths directly instead of discovering them. Legacy mode only. |
| `--unrelated <path> --reason <text>` | Classify a dirty path as unrelated from the command line, pairwise, as an alternative to a story section. |
| `--exclude <glob>` | Add an exclusion pattern. |
| `--project-root <dir>` | Repository root. Defaults to the current directory. |
| `--sentinel-root <path>` / `--skip-sentinel` | Scope or skip the raw authoring-sentinel scan. |

Excluded by default: `.git/**`, `**/bin/**`, `**/obj/**`, `**/node_modules/**`,
`docs/_site/**`, and `_bmad-output/story-automator/**`. Each pattern matches the named
directory wherever it sits, including at the repository root, and covers the directory
entry itself as well as the tree beneath it. Exclusions bound classification and both
halves of reconciliation. An excluded path remains in full JSON evidence and is
labelled `excluded` there and whenever shown in the text notice. It carries no ownership; it also cannot make a story commit `interleaved`.

One carve-out: paths supplied with `--changed-file` bypass git discovery *and*
exclusion filtering, because naming a path explicitly is a stronger signal than a
default pattern. Everything else the validator discovers is filtered.

A File List entry that an exclusion pattern covers still fails: the change to it
contributes no ownership, so it has no matching story-owned change. Resolve it by
removing the entry or narrowing the exclusion — the failure names both edits.

Exit code `0` means validation passed and `1` means it failed. In text mode failures print to stderr,
and the evidence report and notices print to stdout. The validator flushes the report
before writing failures. Redirect stderr to stdout (`2>&1`) to preserve that order
in a single stream. An invalid invocation prints only the invocation error and
validates nothing.

The default text **Commit scope evidence** notice shows up to 12 commits in each
of the non-merge and merge sections, six paths per shown commit, and 12 entries
in each workspace or documented-unrelated section. The separate strict text
notice for documented unrelated paths also shows up to 12 entries. Both notices
omit individual detail lines that exceed 350 characters. The notice counts omitted entries and
points to `--json` for the complete evidence. These limits do not change
validation, failures, JSON output, or legacy text.

For automation, add `--json` to the strict command. Read `failures` and `notices`
as arrays of strings. The `evidence` object contains the resolved `baseline` and
`candidate`, the `story_id`, and separate `commits` and `merges` arrays. Each row
provides its SHA, subject, story-ID match, classification, disposition reason,
ignored declaration and a list of paths with their labels. For example,
`{"path": "src/Editor.cs", "label": "owned"}` identifies a listed delivery path.
`workspace` groups paths by index and working-tree state. `documented_unrelated`
maps declared entries to their reasons. Git paths and subjects normally appear as
Unicode strings. For a value containing non-UTF-8 bytes or beginning with the
reserved prefix `git-bytes:`, the report uses that prefix followed by the complete
original byte sequence in lowercase hexadecimal.

A failed validation can still supply
reviewable evidence. When the range cannot be collected, `evidence` is `null`.

An unresolved index conflict fails strict review, including conflicts on listed
or excluded paths. The workspace report names each conflicted path. Stage the
resolution and run the command again.

## Repository integrity mode

Running the validator without `--story` keeps the authoring-sentinel scan and
also validates the maintained corpus.

### Current v7 ticket store

The validator reads `_bmad-output/initiative-frontcomposer/tickets/tickets.toml`,
the nested epic breakdowns and their joined plans through the BMad ticket tools.
The live plan owns lifecycle status. The archived sprint YAML does not supply
live status and must not be used as a queue.

The validator requires every migrated `v6_key` to resolve to its original
numeric or lettered ticket ID. Started rows need a plan. The 11 individual child
IDs of Stories 11.17–11.19 remain independently resolvable, with no executable
umbrella rows. Epic 11 completed items and final revisions still have to pass
the checks below. Missing or malformed ticket structure or plan metadata fails.

The two `archive-v6/` provenance records, `epics.md` and `sprint-status.yaml`,
must match the pre-migration Git snapshot. Historical retrospective actions and
evidence are validated against that snapshot, not against mutable live files.

### Legacy v6 checkouts

On a legacy checkout, once either maintained planning data or an Epic 11
implementation artifact is present, these inputs are mandatory:

- `_bmad-output/implementation-artifacts/sprint-status.yaml`
- `_bmad-output/planning-artifacts/epics.md`
- both containing artifact directories

The pass is standard-library-only and fail-closed. It validates the independently
declared 11.17a-d, 11.18a-c, and 11.19a-d child manifest; rejects implementable parent
queue rows; and requires child artifact, queue, and planning status to agree. Every
active Epic 11 artifact needs one supported lifecycle status and exactly one matching
queue row. Explicit planning statuses must also map to exactly one row and agree.
Missing inputs, malformed or duplicate rows, unsupported statuses, and ambiguous
mappings are errors rather than reasons to skip validation.

Every declared `epic-<number>` row also agrees with its numeric child queue rows:
`done` requires every child to be `done`, and `backlog` requires every child to
remain `backlog`. A `done` epic must have at least one numeric child row. Epic
statuses are limited to `backlog`, `in-progress`, and `done`; story-only or
retrospective-only statuses fail on an epic. An `in-progress` epic may contain
completed children while it awaits closure. Numeric identities ignore leading
zeros and letter-suffix case. Retrospective rows and approval actions do not count
as numeric children. Diagnostics name the epic and contradicting child in stable
key order.

Done artifacts may not retain unchecked work under `Tasks` or `Review Findings`.
Disposition labels such as `Defer`, `Dismiss`, `Supersede`, and `Reopen` do not resolve
an unchecked row; record the disposition and check the row. Review scope ends at a peer
or higher heading, so an unrelated checklist after the review section is not captured.

Only one active artifact may represent a Story. A historical shadow must use
`status: superseded` and name a different repository-relative `superseded_by` file
under `implementation-artifacts`. The successor must be an active artifact for the
same Story; self-links, missing files, evidence documents, different Story identities,
and chains to another superseded record fail.

A done artifact's optional `final_revision` must be a canonical lowercase 40-character
commit SHA, resolve to a commit, and be an ancestor of `HEAD`. The commit must change at
least one non-artifact delivery path declared by that artifact's `Code Map` or
`File List`; a Story ID in the subject or an artifact-only bookkeeping commit is not
delivery evidence. Root commits are inspected with the same rule.

The eight `E11R-AI-*` records are also checked for unique integrity-bearing fields,
`epic: 11`, their exact implementation-Story mapping, supported `open`/`done` status,
an ISO close date only when done, resolving evidence, and an evidence link to the
active matching Story artifact. E11R-AI-1 stays open while its successor evidence is
not done, and E11R-AI-8 stays open until Story 11.32 itself is done.

Recovery is corrective, not suppressive: restore a missing ledger or child, reconcile
the artifact/queue/planning status, replace stale revisions with reachable delivery
commits, explicitly supersede a shadow, or disposition and check unresolved work. The
repository gate has no per-story exclusion or known-bad bypass.

## Bounded historical inventory validation

Story 11.32's delivered scope is the 21-path Git diff from baseline
`00d4da4788692ee405a081884e78482a9556b0c3` through delivery
`9aad029f837b8ecbd9f58e6f89ffdd76bf403bcf`. From the repository root, replay that
inventory in a disposable copy of the pre-migration snapshot, using its original
artifact and validator. This keeps the historical File List and paths intact:

```bash
run-with-temp bash -eu -c '
checkout="$TMPDIR/story-11-32"
git clone --quiet --shared --no-checkout . "$checkout"
git -C "$checkout" checkout --quiet --detach 26e62843352389622b9633a6a79d7fbfcb9ccbfd
cd "$checkout"
python3 - <<"PY"
import subprocess

baseline = "00d4da4788692ee405a081884e78482a9556b0c3"
delivery = "9aad029f837b8ecbd9f58e6f89ffdd76bf403bcf"
paths = subprocess.check_output(
    ["git", "diff", "--name-only", "-z", baseline, delivery], text=True
).split("\0")[:-1]
assert len(paths) == 21
command = [
    "python3", "eng/validate-story-artifacts.py", "--story",
    "_bmad-output/implementation-artifacts/spec-11-32-epic-11-artifact-integrity-enforcement.md",
]
for path in paths:
    command.extend(["--changed-file", path])
raise SystemExit(subprocess.run(command, check=False).returncode)
PY
'
```

The blocking unit suite separately asserts exact equality between that immutable
diff and the historical File List, including entries with accepted-extra reasons.
This replay validates inventory; it grants no strict commit ownership. Run
`python3 eng/validate-story-artifacts.py` separately for current global integrity.

An old legacy invocation with only `--story` discovers changes from the original
baseline through the current workspace, so it includes later stories and unrelated
dirty paths. Its broader result is not the historical delivery inventory. Strict
and legacy discovery retain their existing meanings.

A missing or empty File List reports one contradiction naming the escaped relative
artifact path, independent of checkout root, baseline, or discovered changes.
A nonempty incomplete list still names the missing changes; unmatched entries
still fail under the existing accepted-extra rules.

## Declaring unrelated workspace state

Dirty paths that are not story output belong under `## Documented Unrelated Changes` or
`## Documented Unrelated Workspace State` (`### ` is also accepted), one bullet per
entry:

```text
- `path/to/file` - short reason
```

An entry naming a directory or submodule covers the paths beneath it, but only for
uncommitted state: a committed path needs its own exact entry, and a bare top-level
name such as `src` is refused. Declared paths stay visible in the report with their
reason, and never enter the File List as story-owned changes.

## Commit classification and path ownership

The strict report keeps commit classification separate from path ownership:

| Commit classification | Meaning | Contributes listed paths to reconciliation |
| --- | --- | --- |
| `owned` | Subject matches the story and every touched path is listed. | Yes |
| `interleaved` | Subject matches the story but at least one touched path is unlisted. This is a hard failure. | Yes, listed paths only |
| `unmapped` | Subject does not match the story but touches a listed path. This is a hard failure unless an allowed non-owning disposition applies. | No |
| `shared` | A declared non-matching commit belongs to shared work. It may classify an otherwise `unmapped` commit only when backed by the immutable historical record. Matching commits remain `owned` or `interleaved`. | No |
| `process` | A declared non-matching commit belongs to workflow-only work. It has the same non-owning authorization boundary as `shared`. | No |
| `bootstrap-owned` | A repository-code-authorized historical recovery. Story prose cannot create this authority. | Yes, authorized listed paths only |
| `historical-owned` | A maintainer-authorized Story 13.7 or Story 17.2 delivery or review commit. Only code can assign it. | Yes, immutable authorized listed paths only |
| `historical-overlap` | A code-authorized Story 17.2 migration or other commit with an exact historical File List overlap. | No |
| `historical-bookkeeping` | One code-authorized Story 17.2 bookkeeping commit whose subject matches the story. | No |
| `unrelated` | Subject does not match and no touched path is listed. | No |

The code-only historical authorizations run before ordinary commit classification.
They apply only to the exact stories and commits described below. Other matching
commits with unlisted paths still fail as `interleaved`.

Each reported path is labelled independently:

- `owned` means the path or its authorized reconciliation destination is listed
  and its commit classification contributes ownership.
- `listed-unowned` means the path is listed but its commit classification contributes no ownership.
- `unowned` means the touched path is outside the story File List.
- `excluded` means an exclusion pattern covers the path, so it is reported but never
  reconciled or classified.

The text report uses `disposition=<classification>` for ordinary commits and merges
with resolution paths. A merge with no resolution paths has the JSON classification
`no-resolution`. Its ordinary text row shows the SHA and subject.

When documented workspace paths overlap, each affected path shows the reason for
its exact entry or, if absent, the closest enclosing classified directory.

A bare canonical story ID anywhere in a commit subject counts as a story match. This
includes prose and generated subjects: `Revert "fix(9.7): ..."` and
`see 9.7 for context` both match Story 9.7. Unless a code-only historical
authorization applies, a matching commit that touches an unlisted,
nonexcluded path is `interleaved`. A `shared` or `process` declaration cannot
suppress that failure.
Authors should therefore keep unrelated subjects free of another story's bare ID and
inspect generated revert subjects before publishing them.

## Story identity

The frontmatter `story_id` is authoritative. It must hold exactly two numeric segments
separated by `.` or `-`, and it must not be empty: a blank value fails instead of
falling back to inference. Zero padding is normalized, so `09-07` and `9.7` are the same
identity and either spelling matches a commit subject.

An explicit `story_id` is cross-checked against the identity the document already
carries in its filename, `title`, and first H1. A contradiction fails closed rather than
silently reclassifying the whole range.

Without an explicit `story_id`, the identity is inferred from those same three sources
and any disagreement between them fails closed.

Identity is parsed for every run, including legacy mode, which never uses the resulting
ID. A malformed or self-contradicting `title`, H1, or filename therefore fails a legacy
run too. Fix the identity, or delete the contradicting text, rather than switching modes.

## What counts as document structure

The validator reads Markdown outside YAML frontmatter, HTML comments, fenced blocks,
and four-space indented examples. An example may therefore show a `## File List`, a declaration row, or
a checked task without injecting one. For general task evidence, the validator reads
visible text in evidence sections and entries under `## Blockers`. Fenced and indented
examples and hidden HTML authoring comments supply no evidence. Text beside a comment
still counts. A new H1 closes the preceding section.

A checked task that claims an output needs evidence for the path it names. Prefer the
repository-relative path. For basename shorthand such as `Widget.cs`, list the full
path in the File List or explicitly account for it in the workspace classification.
A changed file at the repository root can also match by exact name. A checked-out
submodule is an output when the task names its Git pointer. An ordinary directory can
describe the scope of a search. Suffix literals such as `.cs` and assembly names
such as `Widget.Tests` can appear in task prose.

Checked tasks are read from any list marker (`-`, `*`, `+`, `1.`) under a heading named
`Tasks`, `Tasks / Subtasks`, or `Tasks & Acceptance` at levels 2 to 6, with or without a
trailing suffix. A level-1 heading is the document title, not a task section. Nested subsections stay inside the open task section; a `Review Findings`
subsection and its descendants are excluded. A checked item outside any recognized task
section is reported as a notice, and checked work that no recognized section collected
fails closed -- naming whether no heading matched, or whether one matched but the checked
items sit outside it.

An unterminated HTML comment or fenced code block reports its opening line. The
validator also reports unterminated frontmatter and story artifacts it cannot read as UTF-8.

## Commit Scope Dispositions grammar

Put optional declarations under the exact `## Commit Scope Dispositions` heading. Each
declaration is one Markdown bullet with this grammar:

```text
- `<full-40-character-SHA>` | `shared` | <non-empty reason>
```

Use `process` in place of `shared` when the reason describes workflow-only work. The SHA
must be canonical, in the validated range, and declared only once. Multiple reasoned
`shared` or `process` rows are allowed. A disposition never hides the commit or its paths,
never grants ownership, and never suppresses an `interleaved` failure.

The heading is exact, including its level: a `Commit Scope Dispositions` heading at any
other level is reported rather than honoured. Inside the section, a line carrying the `|`
delimiter or a full SHA is a declaration and must satisfy the grammar exactly; anything
else is explanatory prose and is ignored.

A new `shared` or `process` declaration may only classify a commit or merge resolution
that does not touch the story's File List. This check uses the raw Git paths, before
any exclusions. A declaration on a story-matching commit stays inert.

The validator can replay overlapping declarations from one code-pinned, pre-policy
snapshot. The pinned story artifact must be at the same path and match the current
story identity, canonical declared and resolved baseline, and exact declaration
SHA, kind and reason. The intersection with the current File List must not extend
beyond the paths listed in the pinned artifact. If the record is unavailable or
differs, validation fails. The unavailable-record diagnostic names the full pinned
revision to look for in a shallow checkout. An authorized historical overlap is
reported as `listed-unowned` and explains the File List entry without granting ownership.

`bootstrap-owned` is not a general grammar extension. It is accepted only when the
validator itself authorizes the exact artifact, story ID, baseline, commit topology,
guard paths, and immutable path inventory. Copying a declaration cannot create that
authorization.

Excluded paths — the defaults and any `--exclude` pattern — bound committed and
workspace paths alike. An excluded path stays visible in the report and contributes no
reconciliation evidence in either half.

Merge rows contain the paths whose final Git entry differs from every parent.
This includes edits made during the merge and automatic combinations of changes
to the same file. Inherited paths remain on their original commit rows. A listed
resolution can satisfy the File List under the usual ownership rules. An authorized `shared` or `process` declaration can explain a nonmatching merge's resolution.
A declaration on a merge with no resolution paths fails validation. A story-matching
merge that resolves an unlisted, nonexcluded path still fails as `interleaved`.

## Retiring Story 9.7 bootstrap authorization

Keep the exact Story 9.7 exception until the repository maintainer records that
historical replay works from the pinned delivery checkout and that no active
caller requires the current validator to authorize Story 9.7. Move any remaining
historical caller, including the unit test that uses today's validator against
the pinned Story 9.7 checkout, to the archived replay before removing the
exception. Age, an unavailable Git object, or a skipped test is not a retirement
trigger.

Replay from the root of a clean detached checkout of delivery commit
`743618d5e933f18c0d22cab78d675e96ffc251b1`. Run the separately pinned validator
from `496fe0e96f8922cc8524b328764814debd343dba`, which retains the authorization
and adds complete JSON evidence. Do not copy the validator or story from current
`main`.

```bash
(
  set -o pipefail
  git show 496fe0e96f8922cc8524b328764814debd343dba:eng/validate-story-artifacts.py |
    python3 - --story _bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md \
      --candidate 743618d5e933f18c0d22cab78d675e96ffc251b1 --skip-sentinel --json
)
```

Record a passing report with baseline `ceae00a4f9788222ed19153acfc05d68d0bc85d1`.
The row for `fd04bdd97fbdd4976a0f213e46a316be199fd8a9` must classify as
`bootstrap-owned` and show 13 owned paths, including both validator guard
paths, and one visible unowned path. This is historical ownership evidence,
not an approval for a current review.

Once the trigger is met, remove the Story 9.7 tuple, its authorization branch,
and `bootstrap-owned` from the live declaration and ownership vocabularies in
the same change. Migrate the bootstrap-specific tests and documentation to the
pinned replay. Do not edit the historical story or rewrite its commits. As a
negative test, run the new strict validator against the same pinned artifact
and range and require failure with no bootstrap ownership granted. Verify that
ordinary commit-scope tests and the independent Story 13.7 historical recovery
still pass, and that the archived replay still produces the original ownership.

## Story 13.7 historical recovery

The maintainer approved a dedicated code-only recovery for the canonical artifact
`_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`.
Its declared and resolved baseline must both remain
`b9e1490cfe1c51406d3c8d4dc213971d06911a24`, with Story ID `13.7`.

- `7f57da411c3abf8e1d459d0611c49632c07393a7` is the original delivery, whose subject
  lacks the Story ID. Its sole parent is the baseline. All 44 touched paths must
  remain listed and are authorized as owned.
- `ee9762e6c74914ccd33ec1d2caf322bdc21a10b4` has a matching subject and sole parent
  `23fdfaf7257a1bcb089908b5636c613508dd0a7a`. Only its five Testing paths are owned:
  `TestAccessibilityEvidenceRecorder.cs`, `UxAccessibilityAssertions.cs`,
  `UxAnnouncementAssertions.cs`, and `UxAnnouncementCatalog.cs` under
  `src/Hexalith.FrontComposer.Testing/`, plus
  `tests/Hexalith.FrontComposer.Testing.Tests/TestingFailureModeTests.cs`.
  Its other 11 paths remain visible and unowned.

The `HISTORICAL_OWNED_*` constants in `eng/validate-story-artifacts.py` pin the full
path sets. Authorization checks each commit's exact identity, parent, subject-match
state, complete unfiltered touched-path inventory, and immutable File List
intersection. Missing owned entries or listing any historically unowned path refuses
the grant. Later File List entries that neither commit touched do not expand it.
Exclusions still bound reconciliation and never grant ownership.
An ordinary `shared` or `process` declaration cannot downgrade either authorized
commit; the report marks that declaration as ignored and retains historical ownership.

This adds no declaration grammar, CLI flag, or external registry. A
`historical-owned` story declaration is malformed. The Story 9.7 `bootstrap-owned`
authorization and all ordinary `shared`, `process`, and interleaving rules are
unchanged. Published history and the baseline are preserved.

## Story 17.2 v7 history recovery

The canonical v7 plan for *Publish and Exercise the Release Incident Runbook*
retains Story ID `17.2` and baseline `66250f89230e1b261b51ce873c83d96176a9d325`.
The validator pins eight delivery and review commits as `historical-owned`, five
with matching subjects and three without. In those eight rows only, the original
spec reconciles to the v7 plan, the sprint tracker and epic context to their
unchanged v6 archives, and the deferral ledger to the live ledger. The migration
also created ledger archive and source-notes records, but neither is a reconciliation
destination.

The migration `5c1740532b112b5a5f3e281cf9fb9ae7073711c7` and eight unrelated
commits have exact, individually pinned File List intersections. They are reported
as `historical-overlap`, with those paths labelled `listed-unowned` and no
reconciliation contribution. All raw Git paths remain in JSON, including migration
sources and destinations. An aliased path shows its original spelling in `path` and
its destination in `reconciles_to` (`reconciles-to` in text). An exclusion on
either spelling labels the path `excluded` and keeps it out of reconciliation.
If that removes the only evidence for a pinned destination, narrow the exclusion.
Removing the destination from the File List would invalidate the authorization.

All 17 original pinned rows must be present in the strict range. Both
`baseline_commit` and `baseline_revision` on this plan must hold the full pinned
SHA, and the resolved baseline must match. The validator also verifies the
canonical plan path and story ID, each sole parent, subject-match state, complete
raw path inventory, and exact File List intersection before applying any recovery.

If the range includes published bookkeeping commit
`90bd0f62c12412184299abade0dd91f18d8301fb`, the same gate also verifies its sole
parent `85eaea969d1abeef4defc7a5a5646d0bb935a92a`, exact subject `fix: story 17.2`,
complete 14-path inventory, and exact File List intersection of the canonical
plan alone. The code-only `historical-bookkeeping` row retains
`story_id_matches: true`. Without exclusions, JSON reports the plan as
`listed-unowned` and the other 13 paths as `unowned`. It grants no ownership,
aliases, or reconciliation credit. An ignored `shared` or `process` declaration
stays visible. A different commit with the same subject and mixed paths still
fails as `interleaved`.

Exclusions do not alter authorization. None of `historical-owned`,
`historical-overlap`, or `historical-bookkeeping` is a valid story declaration.
These grants do not apply to other commits, other stories, or workspace paths.
